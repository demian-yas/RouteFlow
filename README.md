# RouteFlow

Backend для планирования доставки с одного склада несколькими автомобилями. Логист выбирает заказы и пары «автомобиль, водитель», смотрит маршрут и подтверждает его. Водитель получает свои поездки и отмечает доставку.

## Запуск через Docker Compose

Из корня репозитория в PowerShell при запущенном Docker Desktop:

```powershell
.\scripts\Initialize-Compose.ps1
docker compose up --build --wait
Invoke-RestMethod http://localhost:5188/health
```

Скрипт спрашивает email и пароль первого администратора, создаёт ключ JWT и пароль PostgreSQL в локальном `.env`. Существующий файл сохраняется. Ограничьте доступ к файлу своей учётной записью. PostgreSQL доступен внутри сети Compose, данные сохраняются в томе `pgdata`. При старте API применяет миграции и создаёт администратора, если активного администратора ещё нет. Команда `docker compose down` останавливает сервисы с сохранением тома.

Для оптимизации нужен работающий OSRM. По умолчанию контейнер ожидает его на хосте по адресу `http://host.docker.internal:5190`. Для **небольшого опыта с учебными координатами** можно перед запуском задать `$env:OSRM_URL = 'https://router.project-osrm.org'`. Для своей установки задайте адрес сервера в `OSRM_URL`. Порт API меняется через `ROUTEFLOW_PORT`, источник React через `FRONTEND_ORIGIN`.

## Запуск без Docker

Установите .NET SDK 10 и PostgreSQL. В отдельной базе разработки создайте пользователя с правом создавать таблицы. Например, из psql под администратором PostgreSQL для новой пустой установки:

```sql
CREATE ROLE routeflow_dev LOGIN;
\password routeflow_dev
CREATE DATABASE routeflow_dev OWNER routeflow_dev;
```

Затем из PowerShell:

```powershell
.\scripts\Initialize-LocalSecrets.ps1
$env:Database__Migrate = 'true'
dotnet run --project src/RouteFlow.API --launch-profile http
```

При запросе строки подключения введите `Host=localhost;Port=5432;Database=routeflow_dev;Username=routeflow_dev;Password=<пароль новой роли>`. Скрипт заполняет только отсутствующие User Secrets. Профиль `http` использует Development и порт 5010. Миграции применяются к указанной базе, поэтому проверяйте имя базы перед включением `Database__Migrate`. Локальный OSRM по умолчанию ожидается на порту 5190. Переопределение для запуска без Docker — `Osrm__BaseUrl`. Несколько разрешённых CORS origins задаются через `Cors__Origins__0`, `Cors__Origins__1` и т. д.

При `OptionsValidationException` проверьте настройки проекта API. `Jwt:Key` должен декодироваться из Base64 в 32–128 байт. В репозитории заданы `Jwt:Issuer=RouteFlow`, `Jwt:Audience=RouteFlow.API`, `Jwt:LifetimeMinutes=30`. При запуске вне Development передавайте секреты через окружение или хранилище среды развёртывания. Для пользователей Identity требуется пароль длиной от 12 символов с прописной и строчной буквами, цифрой и специальным символом.

## Контракт для Frontend

Машиночитаемая спецификация OpenAPI со схемами запросов, ответов и Bearer-авторизацией доступна по `GET /openapi/v1.json` в Development и в локальном Compose. Для других сред включается параметром `OpenApi:Enabled`. Используйте JSON для генерации типов TypeScript или импорта в Swagger Editor. API возвращает статусы и роли строками. Абсолютное время передаётся в ISO 8601 со смещением, расстояния в метрах, длительности в секундах. Вес поддерживает до трёх знаков после запятой.

| Ресурс относительно /api | Методы и пути | Доступ |
|---|---|---|
| auth | POST login, GET me | Вход публичный, профиль по JWT |
| users | GET и POST /users, GET и PUT /users/{id}, POST /users/{id}/activate и /deactivate | Administrator |
| users/active-drivers | GET | Administrator, Logistician |
| warehouses | GET, POST, PUT | Чтение сотрудникам, запись Administrator |
| orders | GET и POST /orders, GET и PUT /orders/{id}, POST /orders/{id}/cancel | Administrator, Logistician |
| vehicles | GET и POST /vehicles, GET и PUT /vehicles/{id}, POST /vehicles/{id}/activate и /deactivate | Administrator, Logistician |
| optimization | POST preview, approve, geometry | Administrator, Logistician |
| delivery-routes | GET /delivery-routes, POST /delivery-routes/{id}/cancel | Administrator, Logistician |
| delivery-routes/mine | GET | Driver |
| delivery-routes/{id} | GET, GET /delivery-routes/{id}/geometry | Сотрудники и назначенный водитель |
| delivery-routes/{id} | POST start, POST stops/{stopId}/complete, POST complete после ID маршрута | Назначенный Driver |

`GET /health` проверяет соединение с БД. Для входа отправьте на `POST /api/auth/login` тело `{"email":"admin@example.test","password":"<ваш пароль>"}`. Ответ имеет форму `{"accessToken":"<JWT>","expiresAt":"2030-05-01T10:30:00Z"}`. Передавайте токен в заголовке `Authorization: Bearer <JWT>`. Сервер проверяет подпись, срок, issuer, audience и актуальную учётную запись. В ответ на 401 клиент может предложить повторный вход. Деактивация или смена роли отзывает доступ.

Примеры тел создания:

```json
{"email":"driver@example.test","firstName":"Иван","lastName":"Иванов","role":"Driver","password":"<ваш пароль>"}
```
```json
{"name":"Учебный склад","address":"Точка A","latitude":55.7558,"longitude":37.6176}
```
```json
{"name":"Фургон","licensePlate":"DEMO-1","maxWeight":250.5}
```
```json
{"recipientName":"Учебный получатель","recipientPhone":"000","address":"Точка B","latitude":55.76,"longitude":37.64,"weight":12.5,"deadlineTime":"2030-05-01T15:00:00+03:00","comment":null}
```

Создание возвращает 201 с DTO и ID. PUT и команды жизненного цикла возвращают 204. Склады представлены единственным ресурсом. Отмена заказа разрешена в Pending. Актор, создатель и принадлежность маршрута определяются сервером.

### Preview и подтверждение

Пример `POST /api/optimization/preview`:

```json
{"orderIds":[42],"vehicleAssignments":[{"vehicleId":3,"driverId":"25701156-159a-4a29-ae7e-70ee4ea99174"}],"departureTime":"2030-05-01T08:00:00Z","maxRouteDurationSeconds":28800}
```

Ответ содержит `plan` и `planHash`. В `plan` находятся `warehouse`, `assignedOrdersCount`, `unassignedOrdersCount`, `usedVehiclesCount`, `totalDistance`, `routes`, `unassignedOrders`. Маршрут содержит DTO автомобиля и водителя, вес, расстояние, выезд, возвращение, длительность и остановки. Пример остановки:

```json
{"sequenceNumber":1,"order":{"id":42,"address":"Точка B","coordinate":{"latitude":55.76,"longitude":37.64},"weight":12.5,"deadlineTime":"2030-05-01T12:00:00Z"},"arrivalTime":"2030-05-01T08:05:00Z","completionTime":"2030-05-01T08:25:00Z"}
```

Сохраните исходный запрос и полученный hash вместе с показанным планом. При подтверждении отправьте на `POST /api/optimization/approve` объект `{ "request": <исходный объект preview>, "planHash": "<полученный hash>" }`. Успешный ответ — массив созданных ID, например `[17]`.

Preview выполняет только чтение. При подтверждении сервер внутри транзакции PostgreSQL SERIALIZABLE заново загружает объекты, проверяет доступность, получает матрицы OSRM и пересчитывает допустимый план. SHA-256 от сериализованного серверного DTO связывает подтверждение со всеми показанными остановками, ресурсами и рассчитанными временами. Авторизацию обеспечивает JWT. Результат с другим hash или без маршрутов отклоняется. Запись маршрутов, остановок и перевод заказов в Assigned выполняются одним SaveChanges. Проигравший конкурентный запрос получает 409. После конфликта обновите данные и предложите пользователю новый preview. Таблица сессий не требуется. Повторный расчёт означает дополнительный запрос к OSRM при подтверждении.

### Карта и исполнение

Для preview отправьте в `POST /api/optimization/geometry` склад, координаты заказов в порядке `sequenceNumber` и склад:

```json
[{"latitude":55.7558,"longitude":37.6176},{"latitude":55.76,"longitude":37.64},{"latitude":55.7558,"longitude":37.6176}]
```

Для подтверждённого маршрута вызовите `GET /api/delivery-routes/{id}/geometry`. Сервер хранит снимок точек, OSRM Route строит дорожную линию по запросу. Возвращается GeoJSON LineString вида `{"type":"LineString","coordinates":[[37.6176,55.7558],[37.618,55.756]]}` (фрагмент). Передайте объект в `L.geoJSON(geometry)`. GeoJSON использует порядок долгота, широта. При обновлении дорожных данных OSRM форма линии может измениться. Для исторических маршрутов без снимка точек endpoint возвращает 409. Обычные запросы списка/карточки не обращаются к OSRM.

Начало Planned-маршрута переводит его в InProgress, заказы — в InDelivery. Завершение остановки переводит её заказ в Delivered. После всех остановок водитель завершает маршрут. Отмена Planned-маршрута сотрудником возвращает заказы в Pending. Пока маршрут Planned или InProgress, автомобиль и водитель заняты целиком, включая случаи с разными плановыми датами.

### Ошибки

Ответы используют ProblemDetails с `status` и `title`. Ошибки модели также содержат `errors`. 400 означает некорректный ввод, 401 — недействительные учётные данные, 403 — недостаточную роль, 404 — отсутствующий ресурс или чужой маршрут водителя. 409 сообщает о конфликте состояния, изменении плана или необходимости уточнить адрес. Ошибки сети, непригодная матрица или ответ провайдера дают 502, таймаут — 504. Неожиданная ошибка даёт 500.

## Слои и оптимизация

- **Domain** хранит сущности, вес и правила изменения статусов.
- **Application** организован по функциям. Handler загружает выбранные объекты пакетно, строит отображение ID ↔ позиция, возвращает DTO и выполняет бизнес-сценарии.
- **Optimization** — независимое вычислительное ядро. Greedy обрабатывает заказы по дедлайну и выбирает допустимое добавление в конец маршрута с наименьшим приростом расстояния. 2-opt меняет порядок внутри маршрута и принимает только улучшения с допустимым расписанием. Это эвристика, глобальный минимум не гарантируется.
- **Infrastructure** реализует EF Core, PostgreSQL, Identity, репозитории и HTTP-провайдеры.
- **API** отвечает за HTTP, аутентификацию, роли, CORS, OpenAPI и ProblemDetails.
- **Optimization.Tests** содержит xUnit-проверки алгоритма и адаптера OSRM. Сквозная проверка API находится в `tests/routeflow-e2e.mjs`.

Склад занимает индекс 0 матрицы. Каждый заказ имеет свой индекс по позиции во входном массиве. Обслуживание занимает 1200 секунд. Дедлайн относится к окончанию обслуживания, ограничение длительности включает возвращение. Матрицы направленные, значения округляются вверх. Недостижимое ребро отклоняет весь расчёт. Один автомобиль выполняет одну поездку. Заказы, которые не удалось включить целиком, перечисляются отдельно. Размер задачи ограничен `Osrm:MaxCoordinates` (по умолчанию 50, включая склад).

## Собственный OSRM

Загрузите небольшой региональный файл `.osm.pbf`, покрывающий склад и адреса, например из каталога Geofabrik. Сохраните его как `region.osm.pbf` в отдельную папку, откройте в ней PowerShell. Подготовка CH-графа выполняется один раз на версию набора данных:

```powershell
$mount = "type=bind,source=$((Get-Location).Path),target=/data"
$image = 'ghcr.io/project-osrm/osrm-backend:v5.27.1'
docker run --rm --mount $mount $image osrm-extract -p /opt/car.lua /data/region.osm.pbf
docker run --rm --mount $mount $image osrm-contract /data/region.osrm
docker run --rm --name routeflow-osrm -p 127.0.0.1:5190:5000 --mount $mount $image osrm-routed --algorithm ch /data/region.osrm
```

При размещении OSRM и API в одной Docker-сети используйте DNS-имя сервиса и внутренний порт. Локальный OSRM выполняет Table с `annotations=duration,distance` и Route с `geometries=geojson&overview=full`. Значения `Osrm:BaseUrl`, `TimeoutSeconds` и `MaxCoordinates` проверяются при запуске. [Документация OSRM](https://project-osrm.org/docs/v5.24.0/api/)

## Геокодирование

Пара координат в заказе или складе имеет приоритет. Если обе координаты опущены, создание или изменение адреса вызывает Nominatim Search. При неизменившемся адресе сохраняются текущие координаты. Отправляется только поле адреса. Нулевое количество совпадений или несколько совпадений требуют уточнения либо ручных координат. Публичный провайдер по умолчанию выключен.

Для реальных заказов используйте приватную Nominatim-совместимую службу. Задайте `Geocoding:Enabled=true`, `Geocoding:BaseUrl`, при необходимости `UserAgent` и `TimeoutSeconds`. В Compose используются `GEOCODING_ENABLED` и `GEOCODING_URL`. Для замены контракта внешнего сервиса реализуйте `IGeocodingProvider`.

Публичный Nominatim допускается только при осознанном включении `Geocoding:PublicDemoDataOnly=true` (`PUBLIC_DEMO_DATA_ONLY=true` в Compose) в отдельной учебной установке с синтетическими адресами. Запросы сериализованы с интервалом от одной секунды, одинаковые поиски кэшируются в памяти до 24 часов. Этот режим рассчитан на один процесс API. Автодополнение отсутствует. Для карты на данных OSM укажите атрибуцию «© OpenStreetMap contributors». [Условия использования публичного Nominatim](https://operations.osmfoundation.org/policies/nominatim/)

## Тестирование

```powershell
dotnet restore
dotnet build
dotnet test
node tests/routeflow-e2e.mjs
```

Для последней команды нужны Node.js 20+ и бинарники PostgreSQL. В Windows по умолчанию используется PostgreSQL 17 в Program Files. Для другого пути укажите `PG_BIN`. Запускайте из корня после Debug-сборки, от обычной учётной записи, которой разрешён initdb. Сценарий создаёт временный кластер с новым паролем, случайными портами, миграциями и локальными HTTP-имитациями OSRM/Nominatim. Проверяет создание пользователей, выдачу JWT, изменение заказа, отсутствие записи при preview, устаревшие планы, конкуренцию, отмену, принадлежность маршрута и доставку. Останавливает созданные процессы после проверки.
