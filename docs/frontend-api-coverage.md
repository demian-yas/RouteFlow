# Покрытие API RouteFlow

А обозначает Administrator, С — Administrator и Logistician, В — Driver. ¹ Водителю доступен собственный маршрут. Test Status фиксирует результат браузерной проверки на отдельной базе. Успешные HTTP-ответы сверены с OpenAPI и контроллерами.

| HTTP Method | Endpoint | Role | Frontend Page / Action | Implementation Status | Test Status |
|---|---|---|---|---|---|
| POST | `/api/auth/login` | Публичный | Вход | Реализовано | Пройдено в браузере |
| GET | `/api/auth/me` | Все | Проверка сессии, профиль в шапке | Реализовано | Пройдено в браузере |
| GET | `/api/orders` | С | Заказы · реестр | Реализовано | Пройдено в браузере |
| GET | `/api/orders/{id}` | С | Заказы · карточка | Реализовано | Пройдено в браузере |
| POST | `/api/orders` | С | Заказы · создание | Реализовано | Пройдено в браузере |
| PUT | `/api/orders/{id}` | С | Заказы · редактирование | Реализовано | Пройдено в браузере |
| POST | `/api/orders/{id}/cancel` | С | Карточка · отменить заказ | Реализовано | Пройдено в браузере |
| GET | `/api/vehicles` | С | Автомобили · реестр | Реализовано | Пройдено в браузере |
| GET | `/api/vehicles/{id}` | С | Автомобили · карточка | Реализовано | Пройдено в браузере |
| POST | `/api/vehicles` | С | Автомобили · создание | Реализовано | Пройдено в браузере |
| PUT | `/api/vehicles/{id}` | С | Автомобили · редактирование | Реализовано | Пройдено в браузере |
| POST | `/api/vehicles/{id}/activate` | С | Карточка · активировать | Реализовано | Пройдено в браузере |
| POST | `/api/vehicles/{id}/deactivate` | С | Карточка · деактивировать | Реализовано | Пройдено в браузере |
| GET | `/api/users` | А | Пользователи · реестр | Реализовано | Пройдено в браузере |
| GET | `/api/users/{id}` | А | Пользователи · карточка | Реализовано | Пройдено в браузере |
| POST | `/api/users` | А | Пользователи · создание | Реализовано | Пройдено в браузере |
| PUT | `/api/users/{id}` | А | Пользователи · редактирование | Реализовано | Пройдено в браузере |
| POST | `/api/users/{id}/activate` | А | Карточка · активировать | Реализовано | Пройдено в браузере |
| POST | `/api/users/{id}/deactivate` | А | Карточка · деактивировать | Реализовано | Пройдено в браузере |
| GET | `/api/users/active-drivers` | С | Водители и выбор исполнителя | Реализовано | Пройдено в браузере |
| GET | `/api/warehouses` | С | Карточка склада | Реализовано | Пройдено в браузере |
| POST | `/api/warehouses` | А | Добавить склад | Реализовано | Пройдено в браузере |
| PUT | `/api/warehouses` | А | Редактировать склад | Реализовано | Пройдено в браузере |
| POST | `/api/optimization/preview` | С | Рассчитать маршруты | Реализовано | Пройдено в браузере |
| POST | `/api/optimization/geometry` | С | Карта предварительного плана | Реализовано | Пройдено в браузере |
| POST | `/api/optimization/approve` | С | Подтвердить маршруты | Реализовано | Пройдено в браузере |
| GET | `/api/delivery-routes` | С | Реестр рейсов | Реализовано | Пройдено в браузере |
| GET | `/api/delivery-routes/mine` | В | Мои маршруты | Реализовано | Пройдено в браузере |
| GET | `/api/delivery-routes/{id}` | С / В¹ | Детали рейса | Реализовано | Пройдено в браузере |
| GET | `/api/delivery-routes/{id}/geometry` | С / В¹ | Карта рейса | Реализовано | Пройдено в браузере |
| POST | `/api/delivery-routes/{id}/cancel` | С | Отменить маршрут | Реализовано | Пройдено в браузере |
| POST | `/api/delivery-routes/{id}/start` | В¹ | Начать маршрут | Реализовано | Пройдено в браузере |
| POST | `/api/delivery-routes/{id}/stops/{stopId}/complete` | В¹ | Отметить доставку | Реализовано | Пройдено в браузере |
| POST | `/api/delivery-routes/{id}/complete` | В¹ | Завершить маршрут | Реализовано | Пройдено в браузере |

## Контракты и ограничения

| Операция | Вход → результат | Условие или обработка ошибки |
|---|---|---|
| POST `/api/auth/login` | LoginRequest → AccessTokenDto | 401 при неверных данных |
| GET `/api/auth/me` | JWT → UserDto | 401 при отзыве или истечении |
| GET `/api/orders` | — → OrderDto[] | Поиск и пагинация на клиенте |
| GET `/api/orders/{id}` | id → OrderDto | 404 для отсутствующей записи |
| POST `/api/orders` | CreateOrderCommand → 201 OrderDto | Срок в будущем, положительный вес, пара координат или геокодирование |
| PUT `/api/orders/{id}` | id + CreateOrderCommand → 204 | Только Pending |
| POST `/api/orders/{id}/cancel` | id → 204 | Только Pending |
| GET `/api/vehicles` | — → VehicleDto[] | Поиск и пагинация на клиенте |
| GET `/api/vehicles/{id}` | id → VehicleDto | 404 для отсутствующей записи |
| POST `/api/vehicles` | CreateVehicleCommand → 201 VehicleDto | Уникальный госномер, положительная грузоподъёмность |
| PUT `/api/vehicles/{id}` | id + CreateVehicleCommand → 204 | Грузоподъёмность покрывает вес активного рейса |
| POST `/api/vehicles/{id}/activate` | id → 204 | Для отключённой записи |
| POST `/api/vehicles/{id}/deactivate` | id → 204 | Автомобиль без активного рейса |
| GET `/api/users` | — → UserDto[] | Поиск и пагинация на клиенте |
| GET `/api/users/{id}` | id → UserDto | 404 для отсутствующей записи |
| POST `/api/users` | CreateUserRequest → 201 UserDto | Уникальная почта, пароль по требованиям Identity |
| PUT `/api/users/{id}` | id + UpdateUserRequest → 204 | Защита последнего администратора и роли занятого водителя |
| POST `/api/users/{id}/activate` | id → 204 | Для отключённой записи |
| POST `/api/users/{id}/deactivate` | id → 204 | Защита собственной записи, последнего администратора и занятого водителя |
| GET `/api/users/active-drivers` | — → DriverDto[] | Активные учётные записи водителей |
| GET `/api/warehouses` | — → WarehouseDto | 404 означает отсутствие склада |
| POST `/api/warehouses` | CreateWarehouseCommand → 201 WarehouseDto | Только один склад |
| PUT `/api/warehouses` | UpdateWarehouseCommand → 204 | Перемещение при активных рейсах запрещено |
| POST `/api/optimization/preview` | OptimizeCommand → PreviewResponse | Уникальные пары, свободные ресурсы, Pending, существующий склад |
| POST `/api/optimization/geometry` | Coordinate[] → RouteGeometry | Начало и конец на складе, координаты WGS84 |
| POST `/api/optimization/approve` | ApproveRequest → int[] | Исходный запрос и planHash, при 409 новый расчёт |
| GET `/api/delivery-routes` | — → DeliveryRouteDto[] | Все рейсы |
| GET `/api/delivery-routes/mine` | JWT → DeliveryRouteDto[] | Только назначенные рейсы |
| GET `/api/delivery-routes/{id}` | id → DeliveryRouteDto | Остановки и данные получателей |
| GET `/api/delivery-routes/{id}/geometry` | id → RouteGeometry | 409 для исторической записи без снимка точек |
| POST `/api/delivery-routes/{id}/cancel` | id → 204 | Только Planned, возврат заказов в Pending |
| POST `/api/delivery-routes/{id}/start` | id → 204 | Только Planned |
| POST `/api/delivery-routes/{id}/stops/{stopId}/complete` | id + stopId → 204 | InProgress и незавершённая остановка |
| POST `/api/delivery-routes/{id}/complete` | id → 204 | InProgress и все остановки завершены |

Структуры запросов и ответов определены в `frontend/src/api/contracts.ts`. Команда `npm run sync:api` воспроизводит типы из позиционных записей C# и enum. Роли и статусы сериализуются строками. Время в запросах — ISO 8601 UTC, вес в килограммах, расстояние в метрах, длительность в секундах. Геометрия GeoJSON содержит пары долгота/широта.

Для защищённых операций 401 завершает сессию, 403 показывает отказ в доступе. Для чтения карточек 404 отображает отсутствие записи. Ошибки 400 связаны с валидацией, 409 — с состоянием ресурса или конкурирующей записью, 502 и 504 — с внешними сервисами. После мутаций обновляется серверный кеш. Ошибка геометрии оставляет доступными остановки и повтор загрузки. Технические GET /health и GET /openapi/v1.json вызываются интеграционным стендом.
