# CourseSupport

CourseSupport — веб-приложение для обработки обращений игроков. Игрок может зарегистрироваться, войти в систему, создать тикет и переписываться с поддержкой. Сотрудник поддержки может просматривать свободные тикеты, брать их в работу, отвечать игрокам и менять статус обращения. Приложение также получает сведения о матчах из OpenDota.

## Требования

- Git
- Docker Desktop с Docker Compose
- .NET 8 SDK для применения миграций базы данных
- OpenSSL для создания секретного ключа (обычно уже установлен в macOS и Linux)

## Получение проекта

```bash
git clone <repository-url>
cd CourseSupport
```

Вместо `<repository-url>` укажите HTTPS- или SSH-адрес этого репозитория на GitHub.

## Настройка ключа JWT

Compose читает значение `JWT_KEY` из локального файла `.env`. Создайте этот файл из примера:

```bash
cp .env.example .env
```

Сгенерируйте случайный ключ:

```bash
openssl rand -base64 64
```

Откройте `.env` и замените пример значения на сгенерированный ключ, сохранив префикс `JWT_KEY=`. Не добавляйте `.env` в Git и не отправляйте его содержимое другим людям. Ключ используется для подписи и проверки токенов входа.

## Запуск базы данных и применение миграций

Если инструмент командной строки Entity Framework ещё не установлен, установите его один раз:

```bash
dotnet tool install --global dotnet-ef --version 8.0.11
```

Запустите PostgreSQL:

```bash
docker compose up -d database
```

Загрузите локальный ключ JWT в текущий терминал и примените имеющиеся миграции:

```bash
set -a
source .env
set +a

Jwt__Key="$JWT_KEY" Jwt__Issuer=CourseSupport Jwt__Audience=CourseSupport \
dotnet ef database update \
  --project CourseSupport.Infrastructure \
  --startup-project CourseSupport \
  --connection "Host=localhost;Port=5433;Database=coursesupport;Username=postgres;Password=1234"
```

Настройки JWT нужны приложению и при запуске Entity Framework для применения миграций, поэтому команда передаёт их из `.env`. Миграции не применяются автоматически при запуске приложения; выполните этот шаг для новой базы данных.

## Запуск приложения

```bash
docker compose up --build
```

После запуска контейнеров откройте Swagger:

<http://localhost:8080/swagger/index.html>

Выполните `POST /api/auth/register`, чтобы создать аккаунт, и `POST /api/auth/login`, чтобы получить JWT. В Swagger нажмите **Authorize** и введите токен в формате `Bearer <ваш-токен>`, чтобы вызывать защищённые маршруты. Маршруты саппорта доступны только аккаунтам с ролью Support.

Новые аккаунты получают роль Player. Чтобы локально проверить маршруты саппорта, зарегистрируйте отдельный аккаунт и назначьте ему роль Support в PostgreSQL:

```bash
docker compose exec database psql -U postgres -d coursesupport
```

В командной строке `psql` выполните запрос:

```sql
UPDATE "Players" SET "Role" = 1 WHERE "Email" = 'support@example.com';
```

Замените адрес электронной почты на адрес зарегистрированного аккаунта, выйдите командой `\q` и войдите в аккаунт заново, чтобы получить токен с новой ролью.

## Остановка приложения

Нажмите `Ctrl+C` в терминале, где запущен Compose, затем остановите контейнеры:

```bash
docker compose down
```

Данные PostgreSQL сохранятся в Docker volume. Чтобы удалить локальную базу и все её данные, выполните `docker compose down --volumes`.

## Настройки локальной базы данных

Compose открывает PostgreSQL на `localhost:5433`. Имя базы данных и учётные данные для разработки заданы в `compose.yaml` и `appsettings.json`. Они предназначены только для локального запуска — не используйте их при публикации приложения.
