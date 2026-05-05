<div align="center">
  <img src="2526_BADimov21_project/HireMe.Web/wwwroot/images/hire-me_logo-full_no-bg.png" alt="HireMe Logo" width="400"/>
  
  # HireMe - Информационна платформа за подбор на персонал
  
  [![.NET](https://img.shields.io/badge/.NET-9.0-purple.svg)](https://dotnet.microsoft.com/)
  [![C%23](https://img.shields.io/badge/C%23-13.0-blue.svg)](https://docs.microsoft.com/en-us/dotnet/csharp/)
  [![Entity Framework](https://img.shields.io/badge/EF%20Core-9.0-green.svg)](https://docs.microsoft.com/en-us/ef/core/)
  [![SQL Server](https://img.shields.io/badge/SQL%20Server-2022-red.svg)](https://www.microsoft.com/en-us/sql-server/)
</div>

---

<div align="center">

# ДИПЛОМЕН ПРОЕКТ
**ЗА ДЪРЖАВЕН ЗРЕЛОСТЕН ИЗПИТ**  
**ЗА ПРИДОБИВАНЕ НА ТРЕТА СТЕПЕН НА ПРОФЕСИОНАЛНА КВАЛИФИКАЦИЯ**  
**ЧАСТ ПО ТЕОРИЯ НА ПРОФЕСИЯТА**

---

**Професионална гимназия по компютърно програмиране и иновации - гр. Бургас**

по професия код 481030 „Приложен програмист"  
специалност код 4810301 „Приложно програмиране"

**Автор:**  
Божидар Ангелов Димов, клас XII „В“

**Ръководител-консултант:**  
Росица Бъндева, учител

**Бургас, 2026**

</div>

---

## 📑 Съдържание
1. [🚀 Инсталация и стартиране](#-инсталация-и-стартиране)
2. [🔐 Получаване на административни правомощия](#-получаване-на-административни-правомощия)
3. [📚 Преглед на Doxygen документацията](#-преглед-на-doxygen-документацията)
4. [💻 Полезни команди](#-полезни-команди)
5. [🛠️ Често срещани проблеми](#-често-срещани-проблеми)

---

## 🚀 Инсталация и стартиране

### 1) Системни изисквания

Преди инсталация са необходими:

- .NET SDK 9.0 или по-нова версия: https://dotnet.microsoft.com/en-us/download/dotnet
- SQL Server 2022 (или SQL Server Express): https://www.microsoft.com/en-us/sql-server/sql-server-downloads
- Git: https://git-scm.com/download
- Препоръчително: Visual Studio Code или JetBrains Rider

### 2) Изтегляне на проекта

```bash
git clone https://github.com/codingburgas/2526-dzi-csharp-BADimov21.git
cd 2526-dzi-csharp-BADimov21
cd 2526_BADimov21_project
```

### 3) Конфигурация на връзката с базата данни

В директориите `2526_BADimov21_project`, `HireMe.Web` и `HireMe.Persistence` създайте (ако не съществуват) или редактирайте файловете `.env` със следното съдържание:

```env
ConnectionString=Server=localhost;Database=HireMe;Trusted_Connection=True;TrustServerCertificate=True;
```

Ако използвате SQL Server вход с потребител/парола:

```env
ConnectionString=Server=localhost;Database=HireMe;User Id=your_username;Password=your_password;TrustServerCertificate=True;
```
Забележка: Проверете вашата локална инстанция на SQL Server, може да има различия (най-често - ```localhost\SQLEXPRESS```)!

### 4) Инсталиране на EF Core CLI (ако липсва)

```bash
dotnet tool install --global dotnet-ef
```

Ако вече е инсталиран:

```bash
dotnet tool update --global dotnet-ef
```

### 5) Създаване на базата данни в SSMS

Ако базата HireMe все още не съществува, създайте я ръчно в SQL Server Management Studio:

1. Отворете SQL Server Management Studio (SSMS).
2. Свържете се към SQL Server инстанцията.
3. В панела Object Explorer натиснете с десен бутон върху Databases.
4. Изберете New Database....
5. В полето Database name въведете HireMe.
6. Натиснете OK.

Можете също да изпълните SQL команда в New Query:

```sql
IF DB_ID(N'HireMe') IS NULL
BEGIN
    CREATE DATABASE [HireMe];
END;
```

### 6) Създаване/обновяване на схемата на базата данни (таблици)

Изпълнете командата от папка `2526_BADimov21_project`:

```bash
dotnet ef database update --project HireMe.Persistence --startup-project HireMe.Web
```

### 7) Стартиране на приложението

От папка `2526_BADimov21_project`:

```bash
dotnet run --project HireMe.Web
```

След стартиране в конзолата ще се покажат адресите на приложението (по подразбиране `https://localhost:7013` и `http://localhost:5292`).

### 8) Начално състояние на ролите

При първо стартиране приложението създава основните роли:

- `Admin`
- `HR`
- `Candidate`

---

## 🔐 Получаване на административни правомощия

### Кога се използва

Тази заявка се използва, когато е създаден профил през приложението с произволна роля и се налага да получи административни правомощия чрез роля `Admin`.

### Как да изпълните заявката

1. Отворете SQL Server Management Studio (SSMS).
2. Свържете се към SQL Server инстанцията, която използва проектът.
3. Изберете базата `HireMe`.
4. Отворете `New Query`.
5. Поставете SQL скрипта по-долу.
6. Променете стойността на `@Email` с реалния имейл на потребителя.
7. Натиснете `Execute`.

```sql
-- Смяна на роля: Candidate -> Admin за вече създаден потребител
DECLARE @Email NVARCHAR(256) = N'candidate@example.com'; -- сменете с реалния имейл
DECLARE @UserId INT;
DECLARE @AdminRoleId INT;
DECLARE @CandidateRoleId INT;

SELECT TOP (1) @UserId = u.Id
FROM AspNetUsers u
WHERE u.Email = @Email
   OR u.UserName = @Email
   OR u.NormalizedEmail = UPPER(@Email)
   OR u.NormalizedUserName = UPPER(@Email);

IF @UserId IS NULL
BEGIN
    RAISERROR(N'Потребител с този имейл не е намерен.', 16, 1);
    RETURN;
END;

SELECT @AdminRoleId = r.Id FROM AspNetRoles r WHERE r.Name = 'Admin';
SELECT @CandidateRoleId = r.Id FROM AspNetRoles r WHERE r.Name = 'Candidate';

IF @AdminRoleId IS NULL
BEGIN
    RAISERROR(N'Ролята Admin не е намерена.', 16, 1);
    RETURN;
END;

BEGIN TRY
    BEGIN TRANSACTION;

    IF @CandidateRoleId IS NOT NULL
    BEGIN
        DELETE FROM AspNetUserRoles
        WHERE UserId = @UserId AND RoleId = @CandidateRoleId;
    END;

    IF NOT EXISTS (
        SELECT 1
        FROM AspNetUserRoles ur
        WHERE ur.UserId = @UserId AND ur.RoleId = @AdminRoleId
    )
    BEGIN
        INSERT INTO AspNetUserRoles (UserId, RoleId)
        VALUES (@UserId, @AdminRoleId);
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;

SELECT
    u.Id,
    u.Email,
    r.Name AS CurrentRole
FROM AspNetUsers u
JOIN AspNetUserRoles ur ON ur.UserId = u.Id
JOIN AspNetRoles r ON r.Id = ur.RoleId
WHERE u.Id = @UserId;
```

Успешен резултат: в последната заявка колоната `CurrentRole` е `Admin`.

---

## 📚 Преглед на Doxygen документацията

Генерираната документация е в папка:

```text
2526_BADimov21_documentation/2526_BADimov21_doxygen/html/index.html
```

### Отваряне

1. Отворете папка `doxygen/html`.
2. Стартирайте файла `index.html` в браузър.

### Какво ще видите

- `Classes`: класове и техните методи
- `Files`: файлове по модули
- `Namespaces`: пространства от имена
- `Search`: търсене по клас, метод или поле

### Пример за навигация

За функционалност, свързана с кандидати:

1. Отворете `Search`.
2. Въведете `CandidateService`.
3. Прегледайте методите и XML описанията към тях.

---

## 💻 Полезни команди

### Стартиране на приложението

```bash
cd 2526-dzi-csharp-BADimov21
cd 2526_BADimov21_project
dotnet run --project HireMe.Web
```

### Обновяване на база данни

```bash
cd 2526-dzi-csharp-BADimov21
cd 2526_BADimov21_project
dotnet ef database update --project HireMe.Persistence --startup-project HireMe.Web
```

### Стартиране на тестове

```bash
cd 2526-dzi-csharp-BADimov21
cd 2526_BADimov21_project
dotnet test HireMe.Tests/HireMe.Tests.csproj
```

### Спиране на приложението

В конзолата, в която работи приложението, натиснете `Ctrl + C`.

---

## 🛠️ Често срещани проблеми

### Грешка: `Connection string not found`

- Проверете дали файлът `.env` е в папка `2526_BADimov21_project`.
- Проверете дали ключът е точно `ConnectionString`.

### Грешка: `Login failed` или липса на връзка към SQL Server

- Проверете дали SQL Server услугата е стартирана.
- Проверете дали потребител/парола в connection string са коректни.

### Грешка: `Port is already in use`

- Има друг процес на същия порт.
- Спрете процеса с `Ctrl + C` и стартирайте приложението отново.

---

<div align="center">

> *„Да привлечеш правилните хора в отбора е по-важно от всичко останало."*
> 
> **— Джим Колинс**  
> Американски бизнес консултант и писател  
> *От книгата „От доброто към великото: защо някои компании извършват пробив, а други не"*  
> (HarperBusiness, 2001)

</div>

---

<div align="center">
  <p>Изработено с ❤️ за дипломен проект 2026</p>
  <p>© 2026 HireMe - Информационна платформа за подбор на персонал</p>
</div>
