# Лабораторная работа № 9 — Защита от уязвимостей (CSRF, XSS, SQL-инъекции), Data Annotations и фильтры

Проект **`CustomerOrderApi`** (ASP.NET Core 8.0 Web API + Entity Framework Core + SQL Server + ASP.NET Identity + JWT + SignalR + Swagger UI), выполненный строго по методическим указаниям.

---

## 1. Подключение к базе данных SQL Server (`ProductDb`)

Проект настроен на вашу существующую базу данных **`ProductDb`** на сервере **`localhost\SQLEXPRESS`**.

Чёткая строка подключения задана в двух местах:
1. **`CustomerOrderApi/appsettings.json`**:
   ```json
   "ConnectionStrings": {
     "DefaultConnection": "Server=localhost\\SQLEXPRESS;Database=ProductDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True"
   }
   ```
2. **`CustomerOrderApi/Data/SqlConnectionConfig.cs`** (`DefaultConnectionString` — явная константа в коде с резервным подхватом и безопасным выводом сервера/БД в лог без утечки паролей).

### Как дополнить вашу БД `ProductDb` нужными таблицами
1. **Автоматически при запуске проекта:** класс `DatabaseSchemaInitializer` при старте приложения проверит БД `ProductDb` и сам создаст все недостающие таблицы (`AspNetRoles`, `AspNetUsers`, `AspNetUserRoles`, `AspNetUserClaims`, `AspNetUserLogins`, `AspNetUserTokens`, `AspNetRoleClaims`, `ChatMessages`, `SecurityAuditLogs`), **не трогая и не удаляя** ваши существующие таблицы `dbo.Customers`, `dbo.Orders`, `dbo.Products`.
2. **Или вручную через SQL Server Management Studio (SSMS):** откройте и выполните скрипт **`Database/01_Update_ProductDb_Lab9.sql`** (он идемпотентный и безопасный).
   - *(Дополнительно в папке `Database/02_Optional_Create_Separate_Lab9Db.sql` лежит скрипт на случай, если преподаватель попросит показать развёртывание на отдельной чистой БД `CustomerOrderDb_Lab9`).*

---

## 2. Как запустить через Swagger

> Проект настроен с `<RollForward>Major</RollForward>` в `CustomerOrderApi.csproj`, поэтому он автоматически запускается как на **.NET 8.0**, так и на установленном у вас **.NET 10.0** без необходимости докачивать рантайм 8.0.

1. Откройте решение **`CustomerOrderApi.sln`** в Visual Studio (после обновления ветки сделайте **Сборка → Пересобрать решение** / `Rebuild Solution`).
2. Нажмите **F5** (или кнопку запуска `https` / `http`).
   - Либо через терминал:
     ```bash
     cd CustomerOrderApi
     dotnet run
     ```
3. Браузер автоматически откроет **Swagger UI** по адресу:
   - `https://localhost:7019/swagger` (или `http://localhost:5190/swagger`).
4. При первом старте автоматически создаются роли `Admin`, `User` и учётная запись администратора:
   - **Email:** `admin@example.com`
   - **Пароль:** `Admin123!`

---

## 3. Как авторизоваться и проверить все пункты Лабораторной № 9 в Swagger

### Шаг 1. Получение JWT-токена и авторизация (`[Authorize]`)
1. В Swagger раскройте **`POST /api/Auth/login`** → нажмите **Try it out** → введите:
   ```json
   {
     "email": "admin@example.com",
     "password": "Admin123!"
   }
   ```
2. Скопируйте значение поля `token` из ответа.
3. Нажмите кнопку **Authorize** (замок в правом верхнем углу Swagger), вставьте токен в поле **Bearer** и нажмите **Authorize**.

### Шаг 2. Проверка защиты от SQL-инъекций
- Откройте **`GET /api/Customers/search`** (или `GET /api/Customers/search-sql`).
- Введите в параметр `name` строку атаки:
  ```text
  '; DROP TABLE Customers; --
  ```
- EF Core передаст ввод как SQL-параметр (`@__name_0`), вернёт пустой массив `[]` со статусом `200 OK`, таблица `Customers` останется целой, а попытка атаки запишется в журнал безопасности `dbo.SecurityAuditLogs`.

### Шаг 3. Проверка валидации входных данных (`Data Annotations`) и глобального фильтра (`ValidateModelAttribute`)
- Откройте **`POST /api/Customers`** и отправьте заведомо неверные данные (пустое или длинное имя > 100 символов, некорректный `email`):
  ```json
  {
    "name": "",
    "email": "not-an-email"
  }
  ```
- API вернёт **`400 Bad Request`** с русскоязычными сообщениями из атрибутов `[Required]`, `[StringLength(100)]`, `[EmailAddress]`.

### Шаг 4. Проверка логирования подозрительных запросов и защиты от Stored XSS в API
- В **`POST /api/Customers`** отправьте подозрительное имя:
  ```json
  {
    "name": "Test' -- <script>alert(1)</script>",
    "email": "hacker@example.com"
  }
  ```
- В консоль сервера выведется предупреждение `Подозрительный ввод: ...`, запись попадёт в таблицу **`dbo.SecurityAuditLogs`** (посмотреть её прямо в Swagger можно через **`GET /api/Secure/audit-logs`**), а опасные символы `<script>` будут экранированы перед сохранением.

### Шаг 5. Проверка защиты от XSS в чате (`chat.html`)
- Откройте в браузере `https://localhost:7019/chat.html` (или `http://localhost:5190/chat.html`).
- Войдите под `admin@example.com` / `Admin123!`.
- Попробуйте отправить `<img src=x onerror=alert('XSS')>` — за счёт функции `escapeHtml()`, `textContent` и серверной санации скрипт не выполнится, а отобразится как безопасный текст.

### Шаг 6. Проверка защиты от CSRF (JWT + Anti-Forgery токен)
1. Все контроллеры закрыты атрибутом **`[Authorize]`** (без Bearer-токена возвращается `401 Unauthorized` — защита от межсайтовых запросов на куках).
2. Дополнительно реализована проверка встроенного Anti-Forgery токена:
   - Вызовите **`GET /api/Secure/csrf-token`** и скопируйте `csrfToken`.
   - Если вызвать **`POST /api/Secure/csrf-protected-action`** без заголовка `X-CSRF-TOKEN`, сервер отклонит запрос (`400 Bad Request`).
   - Нажмите **Authorize** в Swagger → вставьте `csrfToken` в поле **`CsrfToken (X-CSRF-TOKEN)`** → повторите запрос и получите `200 OK`.

### Шаг 7. Проверка глобальной обработки ошибок (`ProblemDetails`)
- Вызовите **`GET /api/Secure/test-exception`**.
- Middleware `app.UseExceptionHandler("/error")` перехватит необработанное исключение и вернёт аккуратный JSON формата `ProblemDetails` (`500 Internal Server Error`) без раскрытия стектрейса.

### Шаг 8. Проверка ограничения частоты запросов (`Rate Limiting` — 429)
- Нажмите кнопку **Execute** на любом методе (например, `GET /api/Customers`) **более 5 раз за 10 секунд**.
- На 6-й запрос сервер вернёт статус **`429 Too Many Requests`** (политика Fixed Window: 5 запросов / 10 сек).

### Шаг 9. Исключение конфиденциальных данных из логов
- В `LoggingMiddleware`, `AuthController` и `JwtBearerEvents` заголовки `Authorization`, `Cookie`, `X-CSRF-TOKEN`, а также параметры `password`, `token`, `secret` автоматически маскируются (`[MASKED]` / `***REDACTED***`) и никогда не попадают в консоль логов в открытом виде.
