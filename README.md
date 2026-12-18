# VK Clone

Учебный аналог VK на микросервисах: регистрация и вход, профиль с аватаркой,
друзья и заявки, лента с постами, комментариями и лайками, чат в реальном
времени.

![.NET](https://img.shields.io/badge/.NET-10-512BD4)
![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-Web%20API-512BD4)
![MongoDB](https://img.shields.io/badge/MongoDB-8-47A248)
![React](https://img.shields.io/badge/React-19-61DAFB)
![Docker](https://img.shields.io/badge/Docker-compose-2496ED)

## Возможности

- регистрация и вход по JWT, пароли хранятся через `PasswordHasher`;
- профиль: имя, город, телефон, статус, загрузка и удаление аватара;
- поиск пользователей с пагинацией и пакетная загрузка авторов;
- друзья: заявки, принятие/отклонение, отметка «просмотрено», удаление из друзей;
- лента: посты с картинками, лайки, комментарии, удаление своих записей;
- чат: личные сообщения и доставка через SignalR;
- единый формат ошибок `ProblemDetails`, глобальный обработчик исключений;
- health-check `/health` у каждого сервиса и структурированные логи Serilog.

## Стек

**Backend:** ASP.NET Core 10, MongoDB.Driver, JWT Bearer, SignalR, Swashbuckle,
Serilog, xUnit (тесты в планах).

**Frontend:** React 19, Vite, axios, `@microsoft/signalr`.

**Инфраструктура:** Docker, docker compose, MongoDB 8.

## Архитектура

```mermaid
flowchart LR
    SPA["React + Vite<br/>:8080 / :5173"]

    AUTH["auth<br/>:5143"]
    USER["user<br/>:5260"]
    CONTENT["content<br/>:5119"]
    CHAT["chat<br/>:5281"]

    MONGO[("MongoDB<br/>:27017")]

    SPA -->|"JWT"| AUTH
    SPA -->|"профиль, друзья"| USER
    SPA -->|"лента, посты"| CONTENT
    SPA -->|"сообщения, SignalR"| CHAT

    AUTH --> MONGO
    USER --> MONGO
    CONTENT --> MONGO
    CHAT --> MONGO
```

Каждый сервис — отдельное приложение со своей базой в MongoDB:

| Сервис | База | Ответственность |
| --- | --- | --- |
| `auth` | `auth_db` | аккаунты, хеширование паролей, выдача JWT |
| `user` | `user_db` | профили, друзья, заявки, аватарки |
| `content` | `content_db` | посты, комментарии, лайки |
| `chat` | `chat_db` | сообщения и SignalR-хаб |

## Быстрый запуск

Нужен Docker Desktop.

```bash
docker compose up --build
```

- фронтенд: <http://localhost:8080>
- Swagger: [auth](http://localhost:5143/swagger), [user](http://localhost:5260/swagger),
  [content](http://localhost:5119/swagger), [chat](http://localhost:5281/swagger)
- health: `http://localhost:<port>/health`

JWT-ключ по умолчанию предназначен только для локального запуска. Его можно
переопределить:

```bash
JWT_KEY="my-local-secret-key-32-characters" docker compose up --build
```

Остановить и удалить контейнеры:

```bash
docker compose down
```

Данные MongoDB и загруженные аватарки хранятся в именованных volume
`mongo_data` и `user_avatars`.

## Локальный запуск без Docker

MongoDB:

```bash
cd infra
docker compose up -d
```

Сервисы (каждый в своём терминале):

```bash
cd backend/auth && dotnet run --launch-profile http
cd backend/user && dotnet run --launch-profile http
cd backend/content && dotnet run --launch-profile http
cd backend/chat && dotnet run --launch-profile http
```

Фронтенд:

```bash
cd frontend
npm install
npm run dev
```

Фронт откроется на <http://localhost:5173>.

## Порты

| Что | Порт |
| --- | --- |
| auth | 5143 |
| user | 5260 |
| content | 5119 |
| chat | 5281 |
| frontend (Docker) | 8080 |
| frontend (Vite) | 5173 |
| MongoDB | 27017 |

## API

Все защищённые запросы принимают `Authorization: Bearer <token>`.
В Swagger нажмите **Authorize** и вставьте токен без префикса `Bearer`.

### auth

| Метод | Путь | Описание |
| --- | --- | --- |
| `POST` | `/api/auth/regist` | регистрация |
| `POST` | `/api/auth/login` | вход, возвращает JWT |
| `GET` | `/api/auth/me` | текущий аккаунт |

### user

| Метод | Путь | Описание |
| --- | --- | --- |
| `GET` | `/api/users/profile` | мой профиль |
| `PUT` | `/api/users/profile` | редактировать профиль |
| `POST` | `/api/users/profile/avatar` | загрузить аватар |
| `DELETE` | `/api/users/profile/avatar` | удалить аватар |
| `GET` | `/api/users?page=&pageSize=&search=` | поиск пользователей |
| `GET` | `/api/users/batch?ids=id1,id2` | пакетная загрузка авторов |
| `GET` | `/api/users/{id}` | публичный профиль |
| `GET` | `/api/users/me/friends` | мои друзья |
| `DELETE` | `/api/users/me/friends/{id}` | удалить из друзей |
| `POST` | `/api/users/me/friend-requests/{userId}` | отправить заявку |
| `GET` | `/api/users/me/friend-requests` | входящие заявки |
| `POST` | `/api/users/me/friend-requests/{id}/accept` | принять |
| `POST` | `/api/users/me/friend-requests/{id}/decline` | отклонить |
| `POST` | `/api/users/me/friend-requests/{id}/read` | отметить прочитанной |

### content

| Метод | Путь | Описание |
| --- | --- | --- |
| `POST` | `/api/posts` | создать пост |
| `GET` | `/api/posts/feed?page=&pageSize=` | лента |
| `DELETE` | `/api/posts/{id}` | удалить свой пост |
| `POST` | `/api/posts/{id}/like` | поставить лайк |
| `DELETE` | `/api/posts/{id}/like` | убрать лайк |
| `POST` | `/api/comments` | добавить комментарий |
| `GET` | `/api/comments/{postId}` | комментарии поста |
| `DELETE` | `/api/comments/{id}` | удалить свой комментарий |

### chat

| Метод | Путь | Описание |
| --- | --- | --- |
| `GET` | `/api/messages/{peerId}` | история переписки |
| SignalR | `/hubs/chat` | `SendMessage`, событие `ReceiveMessage` |

## Ошибки API

Сервисы кидают доменные исключения (`backend/Shared/Common/Errors`), а глобальный
обработчик превращает их в `ProblemDetails` по RFC 7807:

```json
{
  "title": "Не найдено",
  "status": 404,
  "detail": "Пост не найден",
  "instance": "/api/posts/123"
}
```

Контроллеры не ловят исключения и не формируют ответы с ошибками — только
вызывают сервис и возвращают результат. Ошибки валидации модели и пустые
ответы 401/403/404 тоже приводятся к `ProblemDetails`.

## Архитектурные решения

- **Тонкие контроллеры.** Контроллер принимает запрос, вызывает сервис и
  возвращает результат. Проверки, правила и формирование ошибок — в сервисах.
- **Доменные исключения.** `NotFoundException`, `ConflictException`,
  `ForbiddenException`, `ValidationException`, `UnauthorizedException`
  наследуются от `AppException` и обрабатываются в одном месте.
- **Репозитории только про данные.** В них остались запросы, фильтры,
  сортировки и индексы. Бизнес-логика (например, лайки и пересчёт счётчика)
  перенесена в сервисы.
- **Создание профиля через фильтр.** `EnsureProfileFilter` в user-сервисе
  гарантирует, что профиль текущего пользователя существует, до выполнения
  любого экшена. Контроллеры об этом не знают.
- **Общая инфраструктура.** `backend/Shared/Common` содержит обработку ошибок,
  расширения для Mongo/JWT/CORS/Swagger/health checks и структурированные логи.
  `Program.cs` каждого сервиса занимает несколько десятков строк.
- **Пакетная загрузка авторов.** Фронтенд запрашивает авторов постов и
  комментариев одним запросом `GET /api/users/batch?ids=...` вместо N+1.
- **Индексы MongoDB.** Создаются при старте: лента по `created_at`, комментарии
  по `post_id`, сообщения по паре пользователей, дружбы по уникальной паре.
- **Health checks.** `/health` проверяет доступность MongoDB и используется в
  `healthcheck` docker compose.

## Структура

```text
backend/
  Shared/
    Common/         ошибки, расширения, health checks, настройки Mongo
  auth/             аккаунты, логин, выдача JWT
  user/             профили, друзья, заявки
  content/          посты, комментарии, лайки
  chat/             сообщения и SignalR
  VkClone.sln
frontend/           React + Vite
infra/              compose только с MongoDB для локальной разработки
docker-compose.yml  весь проект одной командой
```

## Деплой

На Render: конфигурация в `render.yaml`, пошаговая инструкция —
в `DEPLOY_RENDER.md`.

## CI

GitHub Actions (`.github/workflows/ci.yml`) собирает backend-решение и
запускает lint + production-build фронтенда.

## Тесты

Интеграционные тесты на xUnit + `WebApplicationFactory` + Testcontainers
запланированы отдельным этапом. Каркас для них уже готов: сервисы читают
настройки Mongo лениво, поэтому тестовый контейнер можно подставить без
изменения кода.
