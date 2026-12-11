// Run from the repository root after dotnet build. Requires PostgreSQL binaries and Node 20+.
import assert from 'node:assert/strict';
import { spawn, execFileSync } from 'node:child_process';
import { randomBytes } from 'node:crypto';
import { mkdtempSync, writeFileSync, rmSync } from 'node:fs';
import { createServer } from 'node:http';
import { join, resolve } from 'node:path';
import { tmpdir } from 'node:os';
import { once } from 'node:events';
import { setTimeout as delay } from 'node:timers/promises';

const temp = mkdtempSync(join(tmpdir(), 'routeflow-e2e-'));
const data = join(temp, 'db');
const password = randomBytes(24).toString('hex') + 'Aa1!';
const secretFile = join(temp, 'initial-password');
const bin = process.env.PG_BIN ?? (process.platform === 'win32' ? 'C:/Program Files/PostgreSQL/17/bin' : '');
function pg(name, ...args) {
    execFileSync(join(bin, name), args, { stdio: name === 'pg_ctl' ? 'ignore' : 'pipe', windowsHide: true });
}
async function listen(server) {
    server.listen(0, '127.0.0.1');
    await once(server, 'listening');
    return server.address().port;
}
async function freePort() {
    const server = createServer();
    const port = await listen(server);
    await new Promise(done => server.close(done));
    return port;
}

let geocodingCalls = 0;
const roads = createServer((req, res) => {
    res.setHeader('content-type', 'application/json');
    const url = new URL(req.url, 'http://localhost');
    let body;
    if (url.pathname === '/search') {
        geocodingCalls++;
        const match = {lat:'55',lon:'37'};
        const address = url.searchParams.get('q');
        body = address === 'unknown' ? [] : address === 'ambiguous' ? [match,match] :
            address === 'invalid point' ? [{lat:'91',lon:'0'}] : [match];
    } else if (url.pathname.startsWith('/route/')) {
        body = {code:'Ok',routes:[{geometry:{type:'LineString',coordinates:[[37,55],[37.1,55.1],[37,55]]}}]};
    } else if (url.pathname.startsWith('/table/')) {
        const points = url.pathname.split('/').at(-1).split(';');
        const matrix = points.map((_, i) => points.map((_, j) => i === j ? 0 : 55 + i + j));
        body = {code:'Ok',distances:matrix,durations:matrix};
    } else { res.writeHead(404); }
    res.end(JSON.stringify(body));
});
let api, dbRunning = false, log = '';
try {
    const dbPort = await freePort(), apiPort = await freePort(), roadsPort = await listen(roads);
    writeFileSync(secretFile, password, {mode:0o600});
    pg('initdb', '-D', data, '-U', 'routeflow', '-A', 'scram-sha-256', '--encoding=UTF8', '--locale=C', '--pwfile=' + secretFile);
    rmSync(secretFile);
    pg('pg_ctl', '-D', data, '-l', join(temp,'postgres.log'), '-o', '-h 127.0.0.1 -p ' + dbPort, '-w', 'start');
    dbRunning = true;
    const base = 'http://127.0.0.1:' + apiPort;
    const provider = 'http://127.0.0.1:' + roadsPort;
    api = spawn('dotnet', ['RouteFlow.API.dll'], {
        cwd: resolve('src/RouteFlow.API/bin/Debug/net10.0'), windowsHide:true,
        env: {...process.env, ASPNETCORE_ENVIRONMENT:'E2E', ASPNETCORE_URLS:base, OpenApi__Enabled:'true',
            Jwt__Key:randomBytes(48).toString('base64'), Database__Migrate:'true',
            BootstrapAdmin__Email:'admin@example.test', BootstrapAdmin__FirstName:'Test', BootstrapAdmin__LastName:'Admin',
            BootstrapAdmin__Password:password, Osrm__BaseUrl:provider, Geocoding__Enabled:'true', Geocoding__BaseUrl:provider,
            ConnectionStrings__RouteFlow:'Host=127.0.0.1;Port='+dbPort+';Database=postgres;Username=routeflow;Password='+password}
    });
    for (const stream of [api.stdout,api.stderr]) stream.on('data', chunk => { log = (log + chunk).slice(-20000); });
    for (let i=0;i<200;i++) {
        if (api.exitCode !== null) throw Error('API exited before becoming ready');
        if ((await fetch(base+'/health').catch(()=>null))?.ok) break;
        await delay(100);
    }
    const spec = await (await fetch(base+'/openapi/v1.json')).json();
    for (const [path,method] of [['preview','post'],['approve','post'],['geometry','post']]) {
        const operation = spec.paths['/api/optimization/'+path][method];
        assert.ok(operation.requestBody && operation.responses['200'] && operation.security.length);
    }
    console.log('OpenAPI paths:',Object.keys(spec.paths).length);
    async function call(method,path,body,token,status=200) {
        const res = await fetch(base+'/api/'+path,{method,headers:{'content-type':'application/json',
            ...(token?{authorization:'Bearer '+token}:{})},body:body===undefined?undefined:JSON.stringify(body)});
        assert.equal(res.status,status,method+' '+path+' returned '+res.status+' (expected '+status+')');
        if(status>=400 || status===204) return;
        return res.json();
    }
    const login = async email => (await call('POST','auth/login',{email,password})).accessToken;
    await call('GET','orders',undefined,null,401);
    const admin = await login('admin@example.test');
    const makeUser = (email,role) => call('POST','users',{email,password,role,firstName:'Test',lastName:role},admin,201);
    const driver = await makeUser('driver@example.test','Driver');
    const otherDriver = await makeUser('other@example.test','Driver');
    await makeUser('staff@example.test','Logistician');
    const staff = await login('staff@example.test'), driverToken = await login(driver.email), other = await login('other@example.test');
    await call('GET','users',undefined,staff,403);
    const depot = {name:'Depot',address:'Synthetic depot'};
    await call('POST','warehouses',depot,admin,201);
    const vehicle = await call('POST','vehicles',{name:'Van',licensePlate:'TEST1',maxWeight:10.25},staff,201);
    const item = {recipientName:'Test',recipientPhone:'000',address:depot.address,weight:3.125,deadlineTime:'2090-01-02T18:00:00Z'};
    const order = await call('POST','orders',item,staff,201);
    assert.equal(geocodingCalls,1);
    for (const [address,status] of [['unknown',409],['ambiguous',409],['invalid point',502]]) {
        await call('POST','orders',{...item,address},staff,status);
    }
    await call('POST','orders',{...item,latitude:90},staff,400);
    await call('POST','orders',{...item,weight:0.0001},staff,400);
    const req = {orderIds:[order.id],vehicleAssignments:[{vehicleId:vehicle.id,driverId:driver.id}],
        departureTime:'2090-01-02T08:00:00Z',maxRouteDurationSeconds:14400};
    const preview = (body,status=200) => call('POST','optimization/preview',body,staff,status);
    const approval = planHash => ({request:req,planHash});
    await preview({...req,orderIds:[order.id,order.id]},400);
    const first = await preview(req);
    assert.equal(first.plan.assignedOrdersCount,1);
    assert.equal((await call('GET','delivery-routes',undefined,staff)).length,0);
    const orderStatus = async () => (await call('GET','orders/'+order.id,undefined,staff)).status;
    assert.equal(await orderStatus(),'Pending');
    await call('PUT','orders/'+order.id,{...item,weight:4},staff,204);
    await call('POST','optimization/approve',approval(first.planHash),staff,409);
    const fresh = approval((await preview(req)).planHash);
    const approve = () => fetch(base+'/api/optimization/approve',{method:'POST',
        headers:{authorization:'Bearer '+staff,'content-type':'application/json'},body:JSON.stringify(fresh)});
    const responses = await Promise.all([approve(),approve()]);
    assert.deepEqual(responses.map(r=>r.status).sort(),[200,409]);
    const [id] = await responses.find(r=>r.ok).json();
    await call('POST','optimization/approve',fresh,staff,409);
    assert.equal(await orderStatus(),'Assigned');
    const extra = await call('POST','orders',item,staff,201);
    const spare = await call('POST','vehicles',{name:'Spare',licensePlate:'TEST2',maxWeight:10},staff,201);
    for (const assignment of [{vehicleId:vehicle.id,driverId:otherDriver.id},{vehicleId:spare.id,driverId:driver.id}]) {
        await preview({...req,orderIds:[extra.id],vehicleAssignments:[assignment]},409);
    }
    await call('POST','users/'+driver.id+'/deactivate',undefined,admin,409);
    await call('POST','vehicles/'+vehicle.id+'/deactivate',undefined,staff,409);
    await call('POST','delivery-routes/'+id+'/cancel',undefined,staff,204);
    assert.equal(await orderStatus(),'Pending');
    const [again] = await call('POST','optimization/approve',approval((await preview(req)).planHash),staff);
    const route = 'delivery-routes/'+again;
    await call('GET',route,undefined,other,404);
    await call('POST',route+'/start',undefined,other,404);
    await call('GET',route+'/geometry',undefined,other,404);
    assert.equal((await call('GET',route+'/geometry',undefined,driverToken)).type,'LineString');
    await call('POST',route+'/start',undefined,driverToken,204);
    assert.equal(await orderStatus(),'InDelivery');
    await call('POST',route+'/complete',undefined,driverToken,409);
    const [stop] = (await call('GET',route,undefined,driverToken)).stops;
    await call('POST',route+'/stops/'+stop.id+'/complete',undefined,driverToken,204);
    assert.equal(await orderStatus(),'Delivered');
    await call('POST',route+'/complete',undefined,driverToken,204);
    assert.equal((await call('GET',route,undefined,driverToken)).status,'Completed');
    const second = await call('POST','orders',{...item,address:'Second stop',latitude:55.1,longitude:37.1},staff,201);
    const multi = await preview({...req,orderIds:[second.id,extra.id]});
    assert.equal(multi.plan.routes[0].stops.length,2);
    const routePoints = multi.plan.routes[0].stops.map(s=>s.order.coordinate);
    const depotPoint = {latitude:55,longitude:37};
    await call('POST','optimization/geometry',[depotPoint,...routePoints,depotPoint],staff);
    for (const assignment of [{vehicleId:vehicle.id,driverId:otherDriver.id},{vehicleId:spare.id,driverId:driver.id}]) {
        const a = {...req,orderIds:[extra.id]};
        const b = {...req,orderIds:[second.id],vehicleAssignments:[assignment]};
        const plans = await Promise.all([preview(a),preview(b)]);
        const race = await Promise.all([a,b].map((request,i)=>fetch(base+'/api/optimization/approve',{
            method:'POST',headers:{authorization:'Bearer '+staff,'content-type':'application/json'},
            body:JSON.stringify({request,planHash:plans[i].planHash})})));
        assert.deepEqual(race.map(r=>r.status).sort(),[200,409]);
        const [winningRoute] = await race.find(r=>r.ok).json();
        await call('POST','delivery-routes/'+winningRoute+'/cancel',undefined,staff,204);
    }
    await call('POST','users/'+otherDriver.id+'/deactivate',undefined,admin,204);
    await call('GET','delivery-routes/mine',undefined,other,401);
    console.log('PASS PostgreSQL migrations, Identity/JWT, CRUD, preview, approval race, cancellation, ownership, delivery, geometry and geocoding cache');
} catch (error) {
    console.error(log.replaceAll(password,'[redacted]').split('\n').filter(line => /exception|error|fatal/i.test(line)).slice(-12).join('\n'));
    throw error;
} finally {
    if (api && api.exitCode === null && api.signalCode === null) {
        const closed = once(api,'close'); api.kill(); await closed;
    }
    roads.closeAllConnections(); roads.close();
    if (dbRunning) pg('pg_ctl','-D',data,'-m','fast','-w','stop');
    if (resolve(temp).startsWith(resolve(tmpdir(),'routeflow-e2e-'))) rmSync(temp,{recursive:true,force:true});
}
