# Frontend

React 19 + Vite. Точка входа — `src/main.jsx`, API-клиенты и обработка ошибок —
`src/api/client.js`.

## Запуск

```bash
npm install
npm run dev
```

По умолчанию фронт обращается к сервисам на `localhost` (порты 5143, 5260,
5119, 5281). Адреса можно переопределить переменными окружения из
`.env.example`.

## Сборка

```bash
npm run lint
npm run build
```

В Docker фронт собирается в статику и раздаётся через nginx на порту 8080
(см. корневой `docker-compose.yml`).
