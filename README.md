# Лабораторные работы № 9 и № 10 — Защита от уязвимостей (CSRF, XSS, SQLi) и Docker-контейнеризация (Docker Compose)

Проект **`CustomerOrderApi`** (ASP.NET Core Web API + Entity Framework Core + SQL Server + ASP.NET Identity + JWT + SignalR + Swagger UI + Docker / Docker Compose).

---

## Лабораторная работа № 10 — Контейнеризация через Docker и Docker Compose

В корень проекта интегрированы все файлы из методички, адаптированные под вашу структуру (`CustomerOrderApi` + `ProductDb`):

| Файл в корне проекта | Назначение |
|---|---|
| **`.dockerignore`** | Исключает `bin/`, `obj/`, `.vs/`, `.git/`, `.env`, `*.sql`, `*.db`, `*.docx` при сборке Docker-образа |
| **`Dockerfile`** | Многоступенчатая сборка (`sdk:8.0 AS build` → `aspnet:8.0 AS final`) + безопасный непривилегированный пользователь `USER $APP_UID` |
| **`.env`** | Переменные окружения (`SA_PASSWORD`, `ACCEPT_EULA`, `SQL_SERVER`, `SQL_PORT`, `API_PORT=5000`, `DATABASE=ProductDb`, `SQL_USER`) |
| **`docker-compose.yml`** | Поднимает в изолированной сети `app-network` (bridge) сразу **2 контейнера**: API (`customerorderapi-api` на порту `5000:80`) и базу данных SQL Server (`customerorderapi-sqlserver` с томом `sqlserver_data` для сохранения данных) |

### Вариант А (самый простой и надёжный): Запуск API + SQL Server в Docker одной командой

Вам нужно только запустить **Docker Desktop** на компьютере и открыть терминал (PowerShell / CMD / VS Code) в папке проекта (где лежат `CustomerOrderApi.sln` и `docker-compose.yml`):

```bash
# 1. Проверить версии Docker
docker --version
docker compose version

# 2. Собрать образ и запустить связку API + SQL Server
docker compose up --build -d

# 3. Посмотреть логи запуска контейнера API
docker compose logs -f api
```

После запуска откройте в браузере **Swagger UI** в контейнере:
- **http://localhost:5000/swagger**
- Статус контейнера и подключённой БД: **http://localhost:5000/status** (`"runningInContainer": true`)
- Логин администратора создаётся автоматически: **`admin@example.com`** / **`Admin123!`**

#### Как проверить сохранность данных через тома Docker (Volumes) для защиты лабы:
1. Создайте нового клиента через `POST http://localhost:5000/api/Customers` в Swagger.
2. Перезапустите или пересоздайте контейнеры:
   ```bash
   docker compose down
   docker compose up -d
   ```
3. Снова вызовите `GET http://localhost:5000/api/Customers` — добавленный клиент останется на месте, потому что база хранится в именованном томе **`sqlserver_data:/var/opt/mssql`**.

---

### Вариант Б (если преподаватель попросит подключить контейнер к локальному Windows `SQLEXPRESS` через `host.docker.internal`, как в тексте методички)

В коде (`SqlConnectionConfig.cs`) уже поддержаны оба ключа (`DefaultConnection` и `DefaultConnection2`). Чтобы переключить контейнер с Docker-базы на ваш локальный SQL Server на Windows:
1. В **SQL Server Configuration Manager** включите протокол **TCP/IP** на порту `1433` и перезапустите службу SQL Server (`Test-NetConnection -ComputerName localhost -Port 1433` → `TcpTestSucceeded : True`).
2. В **SSMS** (Безопасность → Имена для входа) создайте SQL-логин `userDocker` с паролем `YourStrong!Passw0rd` и ролью `sysadmin` (и включите смешанную проверку подлинности SQL Server and Windows Authentication mode).
3. В файле **`.env`** поменяйте две строчки:
   ```env
   SQL_SERVER=host.docker.internal
   SQL_USER=userDocker
   ```
4. Перезапустите: `docker compose up -d`.

---

### Публикация образа в Docker Hub и запуск на другой машине (по методичке)

```bash
# 1. Вход в учётную запись Docker Hub
docker login

# 2. Проверка списка собранных образов
docker images

# 3. Тегирование образа (замените your_dockerhub_username на ваш логин на hub.docker.com)
docker tag stsr-api your_dockerhub_username/customerorderapi:latest

# 4. Отправка образа в Docker Hub
docker push your_dockerhub_username/customerorderapi:latest

# 5. Скачивание и запуск на другой машине (без установленного .NET SDK)
docker pull your_dockerhub_username/customerorderapi:latest
docker run -p 5000:80 your_dockerhub_username/customerorderapi:latest
```
*(Если папка проекта у вас называется `lab9`, имя локального образа в `docker images` будет `lab9-api` — подставьте его в команду `docker tag`).*

### Рекомендации по безопасности контейнеров (для ответа преподавателю на защите Лабораторной № 10)
1. **Многоступенчатая сборка (`Multi-stage build`)**: исходный код и тяжёлый `.NET SDK` остаются на промежуточном этапе `build`, а в финальный образ попадает только скомпилированный релиз на легковесном `aspnet:8.0`.
2. **Запуск без прав `root` (`USER $APP_UID`)**: в `Dockerfile` включён запуск процесса от непривилегированного пользователя `app`, чтобы при компрометации веб-приложения злоумышленник не получил root-доступ внутри контейнера.
3. **Исключение секретов и лишних файлов (`.dockerignore` + `.env`)**: файл `.env`, локальные базы, `.git` и кэши IDE исключены из контекста сборки, а пароли передаются через переменные окружения.
4. **Сетевая изоляция (`bridge`-сеть `app-network`)**: контейнеры `api` и `sqlserver` общаются внутри собственной изолированной виртуальной сети Docker по имени сервиса `sqlserver`.

---

## Лабораторная работа № 9 — Защита от уязвимостей (работает и локально в Visual Studio на `ProductDb`, и внутри Docker!)

При обычном запуске через **Visual Studio (F5)** проект по-прежнему подключается напрямую к вашей базе **`localhost\SQLEXPRESS` (`ProductDb`)** и открывает `https://localhost:7019/swagger`:

1. **Авторизация JWT (`[Authorize]`)**: `POST /api/Auth/login` (`admin@example.com` / `Admin123!`) → кнопка **Authorize** → вставить токен.
2. **Защита от SQL-инъекций**: `GET /api/Customers/search?name='; DROP TABLE Customers; --` (параметризация LINQ и `FromSqlInterpolated`).
3. **Валидация `Data Annotations` и глобальный фильтр**: `Models/Customer.cs` + `Filters/ValidateModelAttribute.cs` (`400 Bad Request`).
4. **Защита от XSS**: `escapeHtml()` и `textContent` в `wwwroot/chat.html` (`/chat.html`) + серверная санация `InputSanitizer`.
5. **Защита от CSRF**: `[Authorize]` + Anti-Forgery токен (`GET /api/Secure/csrf-token` → `POST /api/Secure/csrf-protected-action` с заголовком `X-CSRF-TOKEN`).
6. **Глобальная обработка ошибок**: `GET /error` и `GET /api/Secure/test-exception` (`500 ProblemDetails` без стектрейса).
7. **Логирование атак и скрытие секретов**: таблица `dbo.SecurityAuditLogs` (`GET /api/Secure/audit-logs`) + маскирование `Authorization`/`password` в `LoggingMiddleware`.
8. **Rate Limiting**: лимит 5 запросов за 10 секунд (`429 Too Many Requests`).
