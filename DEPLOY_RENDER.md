# Деплой на Render

Проект состоит из 5 сервисов на Render и базы MongoDB в MongoDB Atlas:

| Что | Где |
| --- | --- |
| `auth`, `user`, `content`, `chat` | Render Web Service (Docker), план Free |
| Фронтенд (React) | Render Static Site |
| MongoDB | MongoDB Atlas, бесплатный кластер M0 |

Бесплатные сервисы Render засыпают через 15 минут без запросов, поэтому первый запрос после паузы может грузиться 30–60 секунд.

## 1. MongoDB Atlas

1. Зарегистрируйся на https://www.mongodb.com/cloud/atlas/register.
2. Создай бесплатный кластер **M0 Free** (регион лучше Frankfurt, чтобы был ближе к сервисам Render).
3. В разделе **Database Access** создай пользователя базы, запомни логин и пароль.
4. В разделе **Network Access** добавь IP-адрес `0.0.0.0/0` (Allow access from anywhere) — Render не даёт постоянный IP.
5. В разделе **Clusters** нажми **Connect → Drivers** и скопируй строку подключения вида:

   ```text
   mongodb+srv://USER:PASSWORD@cluster0.xxxxx.mongodb.net/?retryWrites=true&w=majority&appName=Cluster0
   ```

   Вместо `USER` и `PASSWORD` подставь данные пользователя из шага 3.
   Отдельные базы `auth_db`, `user_db`, `content_db`, `chat_db` создадутся сами.

## 2. Render

1. Зарегистрируйся на https://render.com через GitHub и дай доступ к репозиторию `sshvch/vkclone`.
2. В Dashboard нажми **New + → Blueprint**.
3. Выбери репозиторий `vkclone`, ветку `main`.
4. Render прочитает `render.yaml` и создаст 4 backend-сервиса, статический сайт фронтенда и группу переменных `vkclone-shared`.
5. Когда попросит `MongoDB__ConnectionString`, вставь строку из Atlas.
6. Нажми **Apply** и дождись окончания сборки всех сервисов.

## 3. Проверка адресов

Render должен выдать адреса:

```text
https://vkclone-sshvch-web.onrender.com      фронтенд
https://vkclone-sshvch-auth.onrender.com     auth
https://vkclone-sshvch-user.onrender.com     user
https://vkclone-sshvch-content.onrender.com  content
https://vkclone-sshvch-chat.onrender.com     chat
```

Если какой-то адрес оказался другим (Render добавил суффикс):

1. В группе переменных `vkclone-shared` обнови `Cors__AllowedOrigins__0` на настоящий адрес фронтенда.
2. В настройках статического сайта обнови `VITE_*` переменные на настоящие адреса сервисов.
3. Нажми **Manual Deploy → Clear build cache & deploy** у фронтенда и передеплой затронутые backend-сервисы.

Проверка backend-сервиса:

```text
https://vkclone-sshvch-auth.onrender.com/health
```

Должно вернуться `Healthy`.

## 4. Ограничения бесплатного тарифа

- Сервисы засыпают после 15 минут простоя, первый запрос идёт 30–60 секунд.
- Загруженные аватарки хранятся в файловой системе контейнера `user` и пропадают после перезапуска/сна. Если нужно, чтобы они сохранялись, можно перенести хранение аватарок в MongoDB.
- Своих денег бесплатный тариф не требует, но Render может попросить привязать карту для подтверждения аккаунта.
