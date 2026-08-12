# Delivery Orders

Веб-приложение для приёмки заказов на доставку: пользователь создаёт заказ, видит его в списке и открывает карточку только для чтения.

## Быстрый запуск

Основной способ запуска:

~~~powershell
docker compose up --build
~~~

На Windows ту же команду можно запускать из WSL:

~~~powershell
wsl -e bash -lc "cd /mnt/d/projects/VerstaTestTask && docker compose up --build"
~~~

После старта:

- приложение: http://localhost:5080;
- Kafka UI: http://localhost:8081;
- OpenAPI в Development/Demo: http://localhost:5080/swagger;
- PostgreSQL для host-tools: localhost:55432.

Compose использует PostgreSQL 16. Если раньше этот проект запускался с другой major-версией PostgreSQL и контейнер падает с ошибкой несовместимого data directory, удалите старый volume:

~~~powershell
docker compose down
docker volume rm verstatesttask_postgres_data
docker compose up --build
~~~

Первый запуск чистого Demo-окружения создаёт три demo-заказа, чтобы список и карточки были сразу видны.

## Возможности

- Создание заказа с обязательными полями: город и адрес отправителя, город и адрес получателя, вес груза и дата забора.
- Автоматическая генерация номера заказа.
- Список заказов от новых к старым.
- Read-only карточка заказа.
- Серверная и клиентская валидация.
- PostgreSQL persistence через EF Core migrations.
- Transactional outbox и публикация `OrderCreatedV1` в Kafka.

## Локальные проверки

Backend:

~~~powershell
dotnet test DeliveryOrders.sln
~~~

Frontend:

~~~powershell
cd src/DeliveryOrders.Web/ClientApp
npm test
npm run build
~~~

Docker smoke-сценарий:

~~~powershell
wsl -e bash -lc "cd /mnt/d/projects/VerstaTestTask && bash scripts/smoke-compose-core.sh"
~~~

Smoke-скрипт проверяет demo-заказы, создание заказа, карточку, SPA fallback и Kafka-сообщение `OrderCreatedV1` без адресов.

## Архитектура

Проект собран как модульный монолит: один репозиторий, одна .NET solution и одно поставляемое web-приложение. ASP.NET Core обслуживает API и раздаёт собранный React frontend как статические файлы.

~~~text
src/
  DeliveryOrders.Web/             ASP.NET Core 9: API, EF Core, фоновые задачи, хостинг UI
    ClientApp/                    React + TypeScript + Vite
tests/
  DeliveryOrders.Tests/           contract, unit и integration tests
docs/
Dockerfile
compose.yaml
~~~

Это не микросервисная архитектура: API и UI разделены в исходниках только потому, что у них разные инструменты сборки и тестирования. Снаружи будет один URL и один контейнер приложения. PostgreSQL и Kafka — инфраструктурные контейнеры локального окружения.

### Почему нет Service/Repository-слоя поверх EF Core

Repository и Unit of Work сами по себе не «плохие» паттерны. Но в этом приложении EF Core уже даёт нужную базу: DbContext отслеживает изменения и фиксирует их одной транзакцией как Unit of Work, а DbSet является repository-like интерфейсом для конкретной сущности.

Дополнительные generic IRepository, IUnitOfWork и сервисы, которые только перенаправляют CRUD-вызовы, здесь дублировали бы API EF Core, скрывали бы полезные возможности LINQ/projection/include и добавляли бы слой без самостоятельной бизнес-ответственности. В частности, атомарное сохранение Order и OutboxMessage должно остаться явно видимым как одна транзакция DbContext.

Поэтому use case живёт рядом с feature Orders: endpoint/handler координирует сценарий, domain содержит правила, а EF Core выполняет persistence. Это не запрет на репозитории: доменный, узкий repository допустим, если появится реальная граница — сложный aggregate, независимый источник данных или инфраструктура, которую действительно нужно заменить. Создавать generic repository или service только ради обёртки над DbContext не нужно.

### Почему Kafka остаётся маленькой

После создания заказа приложение в той же транзакции сохранит событие в outbox. Фоновый worker отправит событие OrderCreatedV1 в Kafka. Это демонстрирует реальный надёжный паттерн: запись заказа не теряется, если брокер временно недоступен.

Отдельный сервис-потребитель специально не создаётся. Для демонстрации сообщения можно посмотреть в Kafka UI. Так Kafka показывает полезный интеграционный контракт, но не превращает маленькое тестовое в набор фиктивных микросервисов.
