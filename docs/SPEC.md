# Спецификация: Delivery Orders

## 1. Назначение и источники требований

**Цель:** реализовать веб-приложение для приёмки заказов на доставку. Пользователь создаёт заказ, видит его в списке и открывает карточку только для чтения.

Первичный источник — [страница тестового задания Versta](https://versta.io/hr/testfordevjun). Из него обязательны:

1. ASP.NET 9 на backend.
2. React.JS на frontend (предпочтительный вариант).
3. Entity Framework.
4. Форма создания с шестью обязательными полями.
5. Список созданных заказов с автоматически сгенерированным номером.
6. Read-only просмотр заказа по клику из списка.
7. Инструкция запуска в корневом README.

Следующие пункты — осознанные расширения для уровня middle, а не якобы требования исходной страницы:

- PostgreSQL;
- Docker / Docker Compose;
- минимальный, но реальный Kafka-flow;
- API-контракт, migrations, health checks, тесты и CI;
- аккуратная валидация, обработка ошибок и адаптивный интерфейс.

## 2. Scope и не-scope

### В scope

- создание, хранение, просмотр списка и карточки заказа;
- серверная и клиентская валидация;
- persistency через EF Core и PostgreSQL;
- OpenAPI для API;
- outbox и публикация события OrderCreatedV1 в Kafka;
- контейнерный запуск всего demo-окружения;
- три idempotent demo-заказа для первого запуска чистого Compose-окружения;
- unit/integration tests и CI;
- русский интерфейс.

### Не в scope

- регистрация, аутентификация, роли и персональные кабинеты;
- редактирование/удаление заказа;
- статусы доставки, назначение курьера, тарифы, оплатa, трекинг;
- геокодирование, карты, внешние API, уведомления;
- поиск, фильтры, пользовательская сортировка и тёмная тема;
- отдельный consumer-сервис, микросервисы, Kubernetes;
- event sourcing, CQRS-framework, message schema registry и другие усложнения без продуктовой причины.

## 3. Пользовательские сценарии и критерии

### SC-01. Создать заказ

1. Пользователь открывает маршрут /orders/new.
2. Заполняет все обязательные поля.
3. Клиент отображает понятные ошибки поля до отправки при явной невалидности.
4. Сервер повторно валидирует входные данные.
5. После успешного POST сервер сохраняет заказ, присваивает номер и создаёт outbox-событие в одной транзакции.
6. UI показывает подтверждение и открывает /orders/{id}.

**Приёмка:** обновление страницы или перезапуск контейнеров не удаляет созданный заказ; номер виден в карточке.

### SC-02. Открыть список

1. Пользователь открывает /orders.
2. Получает заказы, отсортированные от новых к старым.
3. Для каждого заказа видит номер, отправителя, получателя, вес и дату забора.
4. У пустого списка есть корректный empty state и кнопка создания.

**Приёмка:** только что созданный заказ находится в списке и его номер совпадает с карточкой.

### SC-03. Просмотреть заказ

1. Пользователь кликает строку таблицы или карточку на мобильном экране.
2. Открывается /orders/{id}.
3. Все поля и служебные дата/номер доступны только для чтения.
4. Есть явная навигация назад к списку.

**Приёмка:** при прямом переходе по несуществующему id отображается понятный 404-state; формы редактирования нет.

### SC-04. Увидеть интеграционное событие

1. Пользователь создаёт заказ в работающем Docker Compose окружении.
2. Worker публикует OrderCreatedV1 после подтверждения от Kafka.
3. Сообщение можно увидеть в Kafka UI в topic orders.created.v1.

**Приёмка:** в Kafka-сообщении есть eventId, occurredAtUtc, orderId, orderNumber, pickupDate и cargoWeightKg; адреса в него не попадают.

## 4. Архитектура

### 4.1. Выбранная форма

**Модульный монолит:** один репозиторий, одна solution, один production web-container. В коде frontend и backend отделены только границей сборки и ответственности:

~~~text
.
├── src/
│   └── DeliveryOrders.Web/
│       ├── ClientApp/                  React + TypeScript + Vite
│       ├── Features/
│       │   └── Orders/
│       │       ├── Contracts/
│       │       ├── Domain/
│       │       ├── Endpoints/
│       │       └── Validation/
│       ├── Infrastructure/
│       │   ├── Persistence/
│       │   └── Messaging/
│       ├── wwwroot/                    generated UI output; normally ignored
│       └── DeliveryOrders.Web.csproj
├── tests/
│   └── DeliveryOrders.Tests/
├── docs/
├── Dockerfile
├── compose.yaml
├── .env.example
└── DeliveryOrders.sln
~~~

Причина: для этого объёма отдельные репозитории и сервисы повышают стоимость сборки, авторизации, deploy и диагностики, но не создают пользовательской ценности. Сборка React в Dockerfile и раздача результата ASP.NET приложением сохраняют поддержку чистой и дают единую точку запуска.

### 4.2. Стек

| Зона | Решение | Причина |
|---|---|---|
| Web/API | ASP.NET Core 9, C# | Прямое требование задания; один веб-хост. |
| UI | React.JS, TypeScript, Vite | Современное буквальное выполнение React.JS без legacy-интеграции ReactJS.NET. |
| Маршрутизация UI | React Router | Три явных screen routes и прямые ссылки. |
| Формы | React Hook Form + Zod или эквивалент | Явная клиентская UX-валидация; правила обязаны совпадать с серверными, но не обязаны иметь общий runtime-код. |
| Persistence | EF Core 9 + Npgsql/PostgreSQL | Прозрачные migrations и надёжная реляционная БД. |
| Messaging | Confluent.Kafka + transactional outbox | Kafka без риска потерять событие между БД и брокером. |
| Контейнеризация | Multi-stage Dockerfile + Docker Compose | Один предсказуемый запуск для проверки. |
| API docs | OpenAPI/Swagger в Development | Проверяемость контрактов без ручного угадывания. |
| Tests | xUnit contract/unit/integration tests; обязательные Vitest + React Testing Library и один Playwright smoke для UI | Независимый outside-in TDD и защита главного flow, а не количество тестовых файлов. |

Не использовать ReactJS.NET / React.NET. Оно не требуется формулировкой React.JS, не даёт ценности без SSR и несёт legacy-риск в ASP.NET 9.

## 5. Модель данных

### 5.1. Orders

| Поле | Тип | Правило |
|---|---|---|
| id | UUID | Primary key; не показывать как пользовательский номер. |
| number | varchar(40) | Неизменяемый публичный номер, UNIQUE. Предпочтительный формат: ORD- + ULID. |
| sender_city | varchar(100) | Обязательное. |
| sender_address | varchar(250) | Обязательное. |
| recipient_city | varchar(100) | Обязательное. |
| recipient_address | varchar(250) | Обязательное. |
| cargo_weight_kg | numeric(10,3) | Обязательное, положительное число в килограммах. |
| pickup_date | date | Обязательное. |
| created_at_utc | timestamptz | Неизменяемая серверная дата создания в UTC. |

### 5.2. OutboxMessages

| Поле | Тип | Назначение |
|---|---|---|
| id | UUID | eventId и ключ идемпотентности. |
| type | varchar(100) | OrderCreatedV1. |
| payload | jsonb | Версионированный payload события. |
| occurred_at_utc | timestamptz | Время появления доменного факта. |
| processed_at_utc | timestamptz, nullable | Заполняется только после broker acknowledgement. |
| attempts | integer | Счётчик попыток. |
| last_error | text, nullable | Последняя диагностическая ошибка, без секретов. |

Нужны EF Core migrations, ограничения NOT NULL и индекс UNIQUE на Orders.number. Связь заказа с outbox необязательно раскрывать отдельным navigation property: важнее атомарность транзакции.

## 6. Правила валидации

Ниже зафиксированы безопасные продуктовые допущения, которых нет в исходном задании. Они должны одинаково соблюдаться на клиенте и сервере.

| Поле | Правило |
|---|---|
| Город | После trim: 2–100 символов, не состоит только из пробелов. |
| Адрес | После trim: 5–250 символов, не состоит только из пробелов. |
| Вес | Decimal, больше 0 и не больше 99 999.999 кг; максимум 3 знака после запятой. Никакого float/double. |
| Дата забора | DateOnly, сегодня или позже в бизнес-таймзоне Europe/Moscow. |

Не запрещать одинаковые города или адреса: это реальный допустимый случай. Не придумывать справочник городов и адресную маску.

UI обязан локализовать число и дату для русского пользователя; wire format API остаётся предсказуемым: JSON decimal и ISO date YYYY-MM-DD.

## 7. HTTP API

Базовый путь: /api. JSON использует camelCase. Все ошибки следуют RFC 7807 ProblemDetails.

### POST /api/orders

Request:

~~~json
{
  "senderCity": "Санкт-Петербург",
  "senderAddress": "Невский проспект, 1",
  "recipientCity": "Москва",
  "recipientAddress": "Тверская улица, 10",
  "cargoWeightKg": 12.5,
  "pickupDate": "2026-08-12"
}
~~~

Response 201 Created:

~~~json
{
  "id": "uuid",
  "number": "ORD-01J...",
  "senderCity": "Санкт-Петербург",
  "senderAddress": "Невский проспект, 1",
  "recipientCity": "Москва",
  "recipientAddress": "Тверская улица, 10",
  "cargoWeightKg": 12.5,
  "pickupDate": "2026-08-12",
  "createdAtUtc": "2026-08-11T12:00:00Z"
}
~~~

- 400: validation ProblemDetails c errors по полям.
- 201: заголовок Location указывает на GET /api/orders/{id}.

### GET /api/orders?page=1&pageSize=25

Возвращает page-based список, созданный порядок: createdAtUtc DESC, затем id DESC. По умолчанию 25, максимум 100; пагинация не должна скрывать возможность добраться до любого заказа.

~~~json
{
  "items": [ { "id": "uuid", "number": "ORD-01J...", "senderCity": "…", "senderAddress": "…", "recipientCity": "…", "recipientAddress": "…", "cargoWeightKg": 12.5, "pickupDate": "2026-08-12", "createdAtUtc": "…" } ],
  "page": 1,
  "pageSize": 25,
  "totalCount": 1
}
~~~

### GET /api/orders/{id}

- 200: полный read-only DTO заказа.
- 404: ProblemDetails.

### Health

- GET /health/live: процесс приложения запущен.
- GET /health/ready: PostgreSQL доступен. Kafka не должен блокировать создание заказа, потому что есть outbox; его временная недоступность логируется отдельно.

## 8. Kafka: минимально, но по-настоящему

### Правило надёжности

Запрос создания заказа **никогда не ждёт Kafka синхронно**. В одной транзакции PostgreSQL сохраняются Orders и OutboxMessages. BackgroundService периодически читает необработанные сообщения, отправляет их producer-ом Kafka и отмечает processed_at_utc только после подтверждённой доставки.

Это означает at-least-once delivery. Если публикация повторится после сбоя, downstream consumer обязан дедуплицировать по eventId. Для данного тестового consumer не строится.

### Контракт

- Topic: orders.created.v1.
- Key: orderId.
- Type: OrderCreatedV1.
- Событие имеет eventId, occurredAtUtc, orderId, orderNumber, pickupDate, cargoWeightKg.
- Не отправлять адреса, так как downstream-потребителю они не нужны для демонстрации и это лишние персональные данные.
- Логировать только metadata и ошибки, без payload с адресами.

### Retry и диагностика

- При временном сбое увеличить attempts, сохранить last_error и применить bounded exponential backoff.
- Не помечать сообщение обработанным после неуспешной отправки.
- Kafka UI в Compose — доказательство сообщения для reviewer-а.
- Вне Docker допускается Kafka__Enabled=false. Это честно отключает publisher и должно быть видно в логах/configuration; оно не должно подменять отправку фальшивым успехом.

## 10. UI

Полный визуальный бриф в [UI-BRIEF.md](UI-BRIEF.md). Обязательные маршруты:

| Route | Назначение |
|---|---|
| /orders | Список заказов, empty/loading/error state, кнопка создания. |
| /orders/new | Одна короткая форма создания. |
| /orders/:id | Read-only карточка заказа. |

Не делать мастер из нескольких шагов: шесть полей хорошо помещаются в одну форму. На desktop использовать таблицу, на mobile — карточки. После успешного создания показывать короткий toast и переводить в карточку. UI — тёплый современный и только светлый; допустим лёгкий сине-графитовый намёк на Versta без копирования логотипа или чужого интерфейса. Поиск, фильтры, user-controlled sort и тёмная тема не входят в scope.

## 11. Docker и configuration

### Compose services

| Service | Роль |
|---|---|
| web | Единственный production контейнер приложения: API + собранный React. |
| postgres | postgres:17.10-alpine3.24; данные и outbox в named volume. |
| kafka | apache/kafka:4.3.1; single-node KRaft Kafka для локальной демонстрации. |
| kafbat-ui | ghcr.io/kafbat/kafka-ui:v1.5.0; только viewer топика, не часть приложения. |

Требования:

- Один подтверждённый запуск: docker compose up --build.
- Dockerfile multi-stage: Node build ClientApp, .NET restore/publish, затем минимальный ASP.NET runtime image.
- Не использовать latest: фиксировать конкретные версии образов.
- Добавить health checks, named volumes и разумные restart policies.
- web depends_on PostgreSQL и Kafka с condition: service_healthy, но сам всё равно делает retry подключения к PostgreSQL и применяет migrations в development/demo startup предсказуемо. Нельзя полагаться только на порядок depends_on.
- ConnectionStrings__OrdersDb, Kafka__BootstrapServers, Kafka__Topic, Kafka__Enabled и Seed__DemoOrders приходят из environment variables / appsettings. Пароли только через .env, который игнорируется Git; .env.example не содержит секретов.
- Документировать реальные порты и команды в README после проверки.

### Demo seed

Compose запускает web с ASPNETCORE_ENVIRONMENT=Demo и Seed__DemoOrders=true. После migrations приложение идемпотентно добавляет ровно три реалистичных demo-заказа только в пустую таблицу Orders; повторный запуск и существующие пользовательские заказы ничего не дублируют.

- Seed запрещён в Production и выключен по умолчанию во всех обычных appsettings и test environments.
- Demo-заказы имеют валидные города, адреса, вес и будущие даты, вычисленные от управляемого TimeProvider в Europe/Moscow. Номера фиксированы и читаемы: ORD-DEMO-001, ORD-DEMO-002, ORD-DEMO-003; вымышленных delivery-status нет.
- Они записываются только в Orders и не создают OutboxMessages/Kafka events: Kafka smoke всегда создаёт новый заказ через публичный POST и проверяет именно его событие.
- Empty state остаётся обязательным UI-сценарием; UI/integration tests запускают приложение с Seed__DemoOrders=false.

### Локальная Kafka-конфигурация

Использовать KRaft, без ZooKeeper, Connect, Schema Registry и Control Center. Для single-node broker зафиксировать явные значения:

~~~text
KAFKA_NODE_ID=1
KAFKA_PROCESS_ROLES=broker,controller
KAFKA_CONTROLLER_QUORUM_VOTERS=1@kafka:29093
KAFKA_CONTROLLER_LISTENER_NAMES=CONTROLLER
KAFKA_INTER_BROKER_LISTENER_NAME=PLAINTEXT
KAFKA_LISTENER_SECURITY_PROTOCOL_MAP=CONTROLLER:PLAINTEXT,PLAINTEXT:PLAINTEXT,PLAINTEXT_HOST:PLAINTEXT
KAFKA_LISTENERS=CONTROLLER://:29093,PLAINTEXT://:19092,PLAINTEXT_HOST://:9092
KAFKA_ADVERTISED_LISTENERS=PLAINTEXT://kafka:19092,PLAINTEXT_HOST://localhost:9092
KAFKA_LOG_DIRS=/var/lib/kafka/data
KAFKA_OFFSETS_TOPIC_REPLICATION_FACTOR=1
KAFKA_TRANSACTION_STATE_LOG_REPLICATION_FACTOR=1
KAFKA_TRANSACTION_STATE_LOG_MIN_ISR=1
KAFKA_SHARE_COORDINATOR_STATE_TOPIC_REPLICATION_FACTOR=1
KAFKA_SHARE_COORDINATOR_STATE_TOPIC_MIN_ISR=1
KAFKA_AUTO_CREATE_TOPICS_ENABLE=false
~~~

KAFKA_CLUSTER_ID — один раз сгенерированный и сохранённый неизменяемый ID. Его нельзя менять, пока живёт kafka_data volume. Контейнеры web и kafbat-ui подключаются к kafka:19092; host tools — к localhost:9092. У kafbat-ui достаточно имени local и bootstrap server kafka:19092.

Topic orders.created.v1 должен создаваться идемпотентным KafkaTopicInitializer в web-приложении (одна partition, replication factor 1). Он обрабатывает TopicAlreadyExists как успешный результат и логирует временную недоступность для последующей попытки; отдельный init-container ради одного topic не нужен.

## 12. Наблюдаемость, ошибки, безопасность

- Built-in structured logging с request trace/correlation context, не log адресов или секретов.
- ProblemDetails для 400/404/500; production не раскрывает stack trace.
- У UI есть loading, empty, inline validation, API error и not-found states.
- Все database operations async и имеют cancellation token.
- Параметризованные запросы/EF; никаких SQL, собранных из пользовательского ввода.
- Авторизация отсутствует намеренно и должна быть отмечена как out of scope, а не замолчана.

## 13. Проверки и TDD

Полный обязательный процесс описан в [TDD-PROTOCOL.md](TDD-PROTOCOL.md). Для каждого observable behavior сначала независимый Test Author создаёт black-box acceptance-тест и доказывает корректный red; только после этого Implementer пишет минимальный production-код до green и рефакторит. Принятый contract test нельзя менять без Test Change Request, одобренного другой ролью.

### Минимальные automated tests

- Contract/API integration: валидный POST, все обязательные/граничные invalid cases, list/sort/pagination, detail и 404.
- Integration с реальным PostgreSQL: migrations, database UNIQUE number, атомарность Order + OutboxMessage.
- Unit: deterministic validation, генерация/уникальность номера, OrderCreatedV1 payload и retry/ack state dispatcher.
- UI: Vitest + React Testing Library для validation, successful submit/toast/navigation и loading/empty/error/404 states.
- Browser: один стабильный Playwright smoke против Compose — создание в UI, detail и список.
- Docker/Kafka smoke: реальный topic проверяется в Compose. Полноценный отдельный Kafka consumer в тестах не нужен; worker проверяется через producer abstraction на ack/failure.
- Demo seed: в чистом Demo Compose есть ровно три Orders без OutboxMessages; seed выключен в production/test и не мешает empty-state tests.

Публичные тесты проверяют требования без mock-а core behavior. Reviewer дополнительно держит hidden/adversarial suite вне workspace Implementer-а. Перед завершением критические модули проходят Stryker.NET mutation testing с начальной планкой 80% mutation score; line coverage служит только диагностикой.

### CI

Pipeline на push/pull request должен, как минимум:

1. установить Node dependencies с lockfile;
2. выполнить UI lint, acceptance/unit tests и build;
3. restore, format check, build, contract/unit/integration .NET tests;
4. выполнить Stryker.NET для затронутых critical modules и сохранить report;
5. проверить Docker build и docker compose config;
6. не принять изменение accepted test files без одобренного Test Change Request и независимого review.

## 14. Порядок реализации

1. Создать только не-функциональный bootstrap: solution, пустой host, test runners, React/Vite, lockfiles и quality configuration.
2. Test Author формирует матрицу TC и показывает valid red для первой вертикальной части; UI/API/business behavior до этого не реализуется.
3. Повторять Red → Green → Refactor → Challenge для validation/POST, затем list/detail, DB constraints/outbox, UI, Kafka worker и Docker smoke.
4. Implementer добавляет минимальный production-code только в зелёной фазе; принятые Contract/Integration/UI acceptance tests не меняются без TCR.
5. Reviewer запускает hidden/adversarial checks и mutation testing; найденное требование становится новым TC и возвращает работу к red.
6. После всех частей собрать CI, реальные Docker instructions и финальный README, затем пройти ручную приемку ниже.

## 15. Definition of Done

Перед сдачей исполнитель должен подтвердить:

- docker compose up --build запускает все сервисы без ручных скрытых шагов;
- приложение открывается по адресу из README;
- на UI создаётся валидный заказ;
- чистый Compose demo-старт показывает ровно три demo-заказа; повторный старт их не дублирует и не публикует seed-события в Kafka;
- ошибки пустых/невалидных полей читаемы и видны у правильного поля;
- созданный заказ виден в списке, открывается по клику и переживает перезапуск compose;
- POST создаёт запись outbox, а Kafka UI показывает OrderCreatedV1 без адресов;
- API documented через OpenAPI и возвращает корректные 400/404 ProblemDetails;
- для каждого TC есть evidence корректного red, green и независимого review; принятые tests не были ослаблены без TCR;
- public/hidden automated tests, mutation report, build, Docker build и compose config завершились успешно;
- README отражает фактические команды, версии, порты, архитектурные решения и известные ограничения;
- UI проверен хотя бы на 360 px, 768 px и desktop ширине без горизонтального скролла страницы.
