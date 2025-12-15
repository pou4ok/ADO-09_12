using System;
using System.Data;
using System.Data.SqlClient;
using System.Collections.Generic;
using System.Threading;

namespace AdoNetDemo
{
    class Program
    {
        // Строка подключения к базе данных
        private static string connectionString = @"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=AdoNetDemoDB;Integrated Security=True;Connect Timeout=30;Encrypt=False;TrustServerCertificate=False;ApplicationIntent=ReadWrite;MultiSubnetFailover=False";

        static void Main(string[] args)
        {
            Console.WriteLine("=== Демонстрация ADO.NET в C# 7.3 ===\n");

            try
            {
                // Создаем базу данных и таблицы для демонстрации
                InitializeDatabase();

                // Задание 1: Подключение к БД
                Console.WriteLine("Задание 1: Создание первого подключения к БД");
                TestConnection();

                // Задание 2: Простой SELECT запрос
                Console.WriteLine("\nЗадание 2: Выполнение простого SELECT запроса");
                SelectUsers();

                // Задание 3: Использование SqlDataReader
                Console.WriteLine("\nЗадание 3: SqlDataReader для чтения данных");
                ReadUsersWithDataReader();

                // Задание 4: INSERT запрос
                Console.WriteLine("\nЗадание 4: INSERT запрос в ADO.NET");
                InsertUser("Иван Иванов", "ivan@example.com");
                InsertUser("Петр Петров", "petr@example.com");
                InsertUser("Анна Сидорова", "anna@example.com");

                // Показываем добавленных пользователей
                SelectUsers();

                // Задание 5: UPDATE запрос
                Console.WriteLine("\nЗадание 5: UPDATE запрос");
                int updated = UpdateUserEmail(1, "ivan.new@example.com");
                Console.WriteLine("Обновлено записей: " + updated);

                // Задание 6: DELETE запрос
                Console.WriteLine("\nЗадание 6: DELETE запрос");
                Console.WriteLine("Введите ID пользователя для удаления (или 0 для отмены):");
                if (int.TryParse(Console.ReadLine(), out int userId) && userId > 0)
                {
                    DeleteUser(userId);
                }

                // Задание 7: SQL Injection демонстрация
                Console.WriteLine("\nЗадание 7: Параметризованные запросы против SQL Injection");
                DemonstrateSqlInjection();

                // Задание 8: SqlDataAdapter и DataTable
                Console.WriteLine("\nЗадание 8: Использование SqlDataAdapter и DataTable");
                LoadDataTableWithAdapter();

                // Задание 9: DataSet с несколькими таблицами
                Console.WriteLine("\nЗадание 9: DataSet с несколькими таблицами");
                LoadDataSetWithRelations();

                // Задание 10: Обработка исключений
                Console.WriteLine("\nЗадание 10: Обработка исключений при работе с БД");
                TestExceptionHandling();

                Console.WriteLine("\nВсе задания выполнены!");
            }
            catch (Exception ex)
            {
                Console.WriteLine("Критическая ошибка: " + ex.Message);
                Console.WriteLine("Детали: " + ex.StackTrace);
            }

            Console.WriteLine("\nНажмите любую клавишу для выхода...");
            Console.ReadKey();
        }

        #region Инициализация базы данных

        private static void InitializeDatabase()
        {
            try
            {
                // Создаем базу данных, если она не существует
                string masterConnectionString = @"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=master;Integrated Security=True;Connect Timeout=30";

                using (SqlConnection masterConn = new SqlConnection(masterConnectionString))
                {
                    masterConn.Open();

                    // Проверяем существование базы данных
                    string checkDbQuery = "SELECT COUNT(*) FROM sys.databases WHERE name = 'AdoNetDemoDB'";
                    using (SqlCommand checkCmd = new SqlCommand(checkDbQuery, masterConn))
                    {
                        int dbCount = (int)checkCmd.ExecuteScalar();

                        if (dbCount == 0)
                        {
                            Console.WriteLine("Создание базы данных AdoNetDemoDB...");
                            string createDbQuery = "CREATE DATABASE AdoNetDemoDB";
                            using (SqlCommand createCmd = new SqlCommand(createDbQuery, masterConn))
                            {
                                createCmd.ExecuteNonQuery();
                            }
                        }
                    }
                }

                // Создаем таблицы в созданной базе данных
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    // Таблица Users
                    string createUsersTable = @"
                    IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Users]') AND type in (N'U'))
                    BEGIN
                        CREATE TABLE [dbo].[Users](
                            [Id] [int] IDENTITY(1,1) NOT NULL,
                            [Name] [nvarchar](100) NOT NULL,
                            [Email] [nvarchar](100) NOT NULL UNIQUE,
                            [CreatedDate] [datetime] NOT NULL DEFAULT GETDATE(),
                            CONSTRAINT [PK_Users] PRIMARY KEY CLUSTERED ([Id] ASC)
                        )
                    END";

                    // Таблица Orders
                    string createOrdersTable = @"
                    IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Orders]') AND type in (N'U'))
                    BEGIN
                        CREATE TABLE [dbo].[Orders](
                            [Id] [int] IDENTITY(1,1) NOT NULL,
                            [UserId] [int] NOT NULL,
                            [OrderDate] [datetime] NOT NULL,
                            [TotalAmount] [decimal](10,2) NOT NULL,
                            [Description] [nvarchar](200) NULL,
                            CONSTRAINT [PK_Orders] PRIMARY KEY CLUSTERED ([Id] ASC),
                            CONSTRAINT [FK_Orders_Users] FOREIGN KEY ([UserId]) 
                            REFERENCES [dbo].[Users] ([Id]) ON DELETE NO ACTION
                        )
                    END";

                    using (SqlCommand cmd = new SqlCommand(createUsersTable, conn))
                    {
                        cmd.ExecuteNonQuery();
                    }

                    using (SqlCommand cmd = new SqlCommand(createOrdersTable, conn))
                    {
                        cmd.ExecuteNonQuery();
                    }

                    // Очищаем таблицы для чистой демонстрации
                    using (SqlCommand cmd = new SqlCommand("DELETE FROM Orders; DELETE FROM Users;", conn))
                    {
                        cmd.ExecuteNonQuery();
                    }

                    Console.WriteLine("База данных и таблицы инициализированы");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка при инициализации базы данных: " + ex.Message);
                throw;
            }
        }

        #endregion

        #region Задание 1: Подключение к БД

        private static void TestConnection()
        {
            Console.WriteLine("Подключение к базе данных...");

            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    // Открываем соединение
                    connection.Open();

                    // Выводим информацию о подключении
                    Console.WriteLine("Статус подключения: " + connection.State);
                    Console.WriteLine("Версия сервера: " + connection.ServerVersion);
                    Console.WriteLine("База данных: " + connection.Database);
                    Console.WriteLine("Источник данных: " + connection.DataSource);

                    // Закрываем соединение (автоматически в using)
                }

                Console.WriteLine("Подключение успешно установлено и закрыто");
            }
            catch (SqlException sqlEx)
            {
                Console.WriteLine("Ошибка SQL Server: " + sqlEx.Message);
                Console.WriteLine("Номер ошибка: " + sqlEx.Number);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Общая ошибка: " + ex.Message);
            }
        }

        #endregion

        #region Задание 2: Простой SELECT запрос

        private static void SelectUsers()
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    string query = "SELECT Id, Name, Email, CreatedDate FROM Users ORDER BY Id";

                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        using (SqlDataReader reader = command.ExecuteReader())
                        {
                            if (!reader.HasRows)
                            {
                                Console.WriteLine("Таблица Users пуста");
                                return;
                            }

                            // Выводим заголовок таблицы
                            Console.WriteLine(new string('-', 70));
                            Console.WriteLine("| {0,4} | {1,-20} | {2,-25} | {3,-15} |",
                                "ID", "Имя", "Email", "Дата создания");
                            Console.WriteLine(new string('-', 70));

                            // Читаем и выводим данные
                            while (reader.Read())
                            {
                                int id = reader.GetInt32(0);
                                string name = reader.GetString(1);
                                string email = reader.GetString(2);
                                DateTime createdDate = reader.GetDateTime(3);

                                Console.WriteLine("| {0,4} | {1,-20} | {2,-25} | {3,-15} |",
                                    id,
                                    TruncateString(name, 20),
                                    TruncateString(email, 25),
                                    createdDate.ToString("dd.MM.yyyy"));
                            }

                            Console.WriteLine(new string('-', 70));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка при выполнении SELECT: " + ex.Message);
            }
        }

        private static string TruncateString(string value, int maxLength)
        {
            if (string.IsNullOrEmpty(value)) return value;
            return value.Length <= maxLength ? value : value.Substring(0, maxLength - 3) + "...";
        }

        #endregion

        #region Задание 3: Использование SqlDataReader

        private static void ReadUsersWithDataReader()
        {
            int recordCount = 0;

            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    string query = "SELECT Id, Name, Email, CreatedDate FROM Users ORDER BY Id";

                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        using (SqlDataReader reader = command.ExecuteReader())
                        {
                            // Получаем информацию о колонках
                            int idIndex = reader.GetOrdinal("Id");
                            int nameIndex = reader.GetOrdinal("Name");
                            int emailIndex = reader.GetOrdinal("Email");
                            int dateIndex = reader.GetOrdinal("CreatedDate");

                            Console.WriteLine("Чтение данных с помощью SqlDataReader:");

                            while (reader.Read())
                            {
                                recordCount++;

                                // Получаем значения с помощью GetXXX методов
                                int id = reader.GetInt32(idIndex);
                                string name = reader.GetString(nameIndex);
                                string email = reader.GetString(emailIndex);
                                DateTime createdDate = reader.GetDateTime(dateIndex);

                                Console.WriteLine("  Запись #{0}: ID={1}, Имя='{2}', Email='{3}', Дата='{4}'",
                                    recordCount, id, name, email, createdDate.ToString("dd.MM.yyyy HH:mm:ss"));
                            }
                        }
                    }
                }

                Console.WriteLine("Всего прочитано записей: " + recordCount);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка при чтении данных: " + ex.Message);
            }
        }

        #endregion

        #region Задание 4: INSERT запрос

        private static bool InsertUser(string name, string email)
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    // Используем параметризованный запрос для безопасности
                    string query = @"
                    INSERT INTO Users (Name, Email) 
                    VALUES (@Name, @Email);
                    SELECT SCOPE_IDENTITY();";

                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        // Добавляем параметры
                        command.Parameters.AddWithValue("@Name", name);
                        command.Parameters.AddWithValue("@Email", email);

                        // Выполняем запрос и получаем ID новой записи
                        object result = command.ExecuteScalar();

                        if (result != null && result != DBNull.Value)
                        {
                            int newId = Convert.ToInt32(result);
                            Console.WriteLine("Пользователь добавлен успешно. Новый ID: " + newId);
                            return true;
                        }
                    }
                }

                return false;
            }
            catch (SqlException sqlEx)
            {
                // Обрабатываем нарушение уникальности (дублирование email)
                if (sqlEx.Number == 2627) // Номер ошибки для нарушения UNIQUE constraint
                {
                    Console.WriteLine("Ошибка: Пользователь с email '" + email + "' уже существует");
                }
                else if (sqlEx.Number == 547) // Ошибка ограничений FOREIGN KEY, CHECK и т.д.
                {
                    Console.WriteLine("Ошибка ограничения: " + sqlEx.Message);
                }
                else
                {
                    Console.WriteLine("Ошибка SQL Server при добавлении пользователя: " + sqlEx.Message);
                }
                return false;
            }
            catch (Exception ex)
            {
                Console.WriteLine("Общая ошибка при добавлении пользователя: " + ex.Message);
                return false;
            }
        }

        #endregion

        #region Задание 5: UPDATE запрос

        private static int UpdateUserEmail(int userId, string newEmail)
        {
            int rowsAffected = 0;

            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    // Сначала проверяем существование пользователя
                    string checkQuery = "SELECT COUNT(*) FROM Users WHERE Id = @UserId";

                    using (SqlCommand checkCommand = new SqlCommand(checkQuery, connection))
                    {
                        checkCommand.Parameters.AddWithValue("@UserId", userId);
                        int userExists = (int)checkCommand.ExecuteScalar();

                        if (userExists == 0)
                        {
                            Console.WriteLine("Пользователь с ID " + userId + " не найден");
                            return 0;
                        }
                    }

                    // Обновляем email
                    string updateQuery = @"
                    UPDATE Users 
                    SET Email = @NewEmail 
                    WHERE Id = @UserId";

                    using (SqlCommand updateCommand = new SqlCommand(updateQuery, connection))
                    {
                        // Используем SqlParameter для явного указания типа
                        SqlParameter userIdParam = new SqlParameter("@UserId", SqlDbType.Int);
                        userIdParam.Value = userId;
                        updateCommand.Parameters.Add(userIdParam);

                        SqlParameter emailParam = new SqlParameter("@NewEmail", SqlDbType.NVarChar, 100);
                        emailParam.Value = newEmail;
                        updateCommand.Parameters.Add(emailParam);

                        // Выполняем обновление
                        rowsAffected = updateCommand.ExecuteNonQuery();

                        if (rowsAffected > 0)
                        {
                            Console.WriteLine("Email пользователя с ID " + userId + " успешно обновлен");
                        }
                    }
                }
            }
            catch (SqlException sqlEx)
            {
                if (sqlEx.Number == 2627) // Нарушение уникальности
                {
                    Console.WriteLine("Ошибка: Email '" + newEmail + "' уже используется другим пользователем");
                }
                else
                {
                    Console.WriteLine("Ошибка SQL Server при обновлении: " + sqlEx.Message);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Общая ошибка при обновлении: " + ex.Message);
            }

            return rowsAffected;
        }

        #endregion

        #region Задание 6: DELETE запрос

        private static bool DeleteUser(int userId)
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    // Проверяем существование пользователя
                    string checkQuery = "SELECT Name, Email FROM Users WHERE Id = @UserId";
                    string userName = "";
                    string userEmail = "";

                    using (SqlCommand checkCommand = new SqlCommand(checkQuery, connection))
                    {
                        checkCommand.Parameters.AddWithValue("@UserId", userId);

                        using (SqlDataReader reader = checkCommand.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                userName = reader.GetString(0);
                                userEmail = reader.GetString(1);
                            }
                            else
                            {
                                Console.WriteLine("Пользователь с ID " + userId + " не найден");
                                return false;
                            }
                        }
                    }

                    // Запрашиваем подтверждение
                    Console.WriteLine("Вы действительно хотите удалить пользователя?");
                    Console.WriteLine("  ID: " + userId);
                    Console.WriteLine("  Имя: " + userName);
                    Console.WriteLine("  Email: " + userEmail);
                    Console.Write("Введите 'ДА' для подтверждения: ");

                    string confirmation = Console.ReadLine();

                    if (confirmation.ToUpper() != "ДА")
                    {
                        Console.WriteLine("Удаление отменено");
                        return false;
                    }

                    // Пытаемся удалить пользователя
                    string deleteQuery = "DELETE FROM Users WHERE Id = @UserId";

                    using (SqlCommand deleteCommand = new SqlCommand(deleteQuery, connection))
                    {
                        deleteCommand.Parameters.AddWithValue("@UserId", userId);

                        int rowsAffected = deleteCommand.ExecuteNonQuery();

                        if (rowsAffected > 0)
                        {
                            Console.WriteLine("Пользователь успешно удален");
                            return true;
                        }
                        else
                        {
                            Console.WriteLine("Пользователь не был удален (возможно, был удален ранее)");
                            return false;
                        }
                    }
                }
            }
            catch (SqlException sqlEx)
            {
                // Ошибка ссылочной целостности (есть связанные записи в Orders)
                if (sqlEx.Number == 547)
                {
                    Console.WriteLine("Ошибка: Нельзя удалить пользователя, так как у него есть связанные заказы");
                    Console.WriteLine("Сначала удалите все заказы пользователя или используйте каскадное удаление");
                }
                else
                {
                    Console.WriteLine("Ошибка SQL Server при удалении: " + sqlEx.Message);
                }
                return false;
            }
            catch (Exception ex)
            {
                Console.WriteLine("Общая ошибка при удалении: " + ex.Message);
                return false;
            }
        }

        #endregion

        #region Задание 7: Демонстрация SQL Injection

        private static void DemonstrateSqlInjection()
        {
            Console.WriteLine("Демонстрация уязвимости SQL Injection:\n");

            // Создаем тестового пользователя
            InsertUser("Тестовый Пользователь", "test@example.com");

            // Метод 1: Уязвимый метод (конкатенация строк)
            Console.WriteLine("1. Уязвимый метод (конкатенация строк):");
            string maliciousInput = "test@example.com'; DELETE FROM Users; --";
            Console.WriteLine("  Входные данные: " + maliciousInput);
            VulnerableGetUserByEmail(maliciousInput);

            // Метод 2: Безопасный метод (параметризованный запрос)
            Console.WriteLine("\n2. Безопасный метод (параметризованный запрос):");
            Console.WriteLine("  Входные данные: " + maliciousInput);
            SafeGetUserByEmail(maliciousInput);

            Console.WriteLine("\nОбъяснение:");
            Console.WriteLine("- В уязвимом методе входные данные напрямую вставляются в SQL запрос");
            Console.WriteLine("- Злоумышленник может ввести код SQL, который будет выполнен");
            Console.WriteLine("- В безопасном методе параметры передаются отдельно от запроса");
            Console.WriteLine("- SQL Server обрабатывает параметры как данные, а не как код");
        }

        // Уязвимый метод (конкатенация строк)
        private static void VulnerableGetUserByEmail(string email)
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    // ОПАСНО: конкатенация строк напрямую в запросе
                    string query = "SELECT * FROM Users WHERE Email = '" + email + "'";
                    Console.WriteLine("  Выполняемый запрос: " + query);

                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        using (SqlDataReader reader = command.ExecuteReader())
                        {
                            int count = 0;
                            while (reader.Read()) count++;
                            Console.WriteLine("  Найдено записей: " + count);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("  Ошибка: " + ex.Message);
            }
        }

        // Безопасный метод (параметризованный запрос)
        private static void SafeGetUserByEmail(string email)
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    // БЕЗОПАСНО: использование параметров
                    string query = "SELECT * FROM Users WHERE Email = @Email";
                    Console.WriteLine("  Выполняемый запрос: " + query);
                    Console.WriteLine("  Параметр @Email: " + email);

                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@Email", email);

                        using (SqlDataReader reader = command.ExecuteReader())
                        {
                            int count = 0;
                            while (reader.Read()) count++;
                            Console.WriteLine("  Найдено записей: " + count);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("  Ошибка: " + ex.Message);
            }
        }

        #endregion

        #region Задание 8: Использование SqlDataAdapter и DataTable

        private static void LoadDataTableWithAdapter()
        {
            try
            {
                Console.WriteLine("Загрузка данных в DataTable с помощью SqlDataAdapter...");

                DataTable usersTable = new DataTable("Users");

                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    // Создаем адаптер
                    SqlDataAdapter adapter = new SqlDataAdapter("SELECT * FROM Users", connection);

                    // Заполняем DataTable
                    adapter.Fill(usersTable);

                    Console.WriteLine("Загружено записей: " + usersTable.Rows.Count);

                    // Выводим данные из DataTable
                    if (usersTable.Rows.Count > 0)
                    {
                        Console.WriteLine("\nДанные из DataTable:");
                        Console.WriteLine(new string('-', 60));

                        // Выводим заголовки колонок
                        foreach (DataColumn column in usersTable.Columns)
                        {
                            Console.Write("{0,-15} | ", column.ColumnName);
                        }
                        Console.WriteLine();
                        Console.WriteLine(new string('-', 60));

                        // Выводим данные
                        foreach (DataRow row in usersTable.Rows)
                        {
                            foreach (DataColumn column in usersTable.Columns)
                            {
                                Console.Write("{0,-15} | ",
                                    row[column] is DBNull ? "NULL" : row[column].ToString());
                            }
                            Console.WriteLine();
                        }

                        Console.WriteLine(new string('-', 60));

                        // Демонстрация работы с DataRow
                        Console.WriteLine("\nДемонстрация работы с DataRow:");
                        if (usersTable.Rows.Count > 0)
                        {
                            DataRow firstRow = usersTable.Rows[0];
                            Console.WriteLine("Первая запись: ID={0}, Имя='{1}', Email='{2}'",
                                firstRow["Id"], firstRow["Name"], firstRow["Email"]);

                            // Изменение данных в DataTable
                            Console.WriteLine("Изменение данных в DataTable...");
                            firstRow["Name"] = firstRow["Name"] + " (изменено)";
                            Console.WriteLine("После изменения: Имя='{0}'", firstRow["Name"]);

                            // Добавление новой строки
                            DataRow newRow = usersTable.NewRow();
                            newRow["Name"] = "Новый Пользователь";
                            newRow["Email"] = "new@example.com";
                            newRow["CreatedDate"] = DateTime.Now;
                            usersTable.Rows.Add(newRow);

                            Console.WriteLine("Добавлена новая строка. Всего строк: " + usersTable.Rows.Count);

                            // Фильтрация данных в DataTable
                            DataRow[] filteredRows = usersTable.Select("Email LIKE '%example.com%'");
                            Console.WriteLine("Найдено пользователей с example.com: " + filteredRows.Length);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка при загрузке DataTable: " + ex.Message);
            }
        }

        #endregion

        #region Задание 9: DataSet с несколькими таблицами

        private static void LoadDataSetWithRelations()
        {
            try
            {
                Console.WriteLine("Загрузка DataSet с несколькими таблицами...");

                // Создаем тестовые заказы для демонстрации связей
                CreateTestOrders();

                DataSet dataSet = new DataSet("AdoNetDemo");

                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    // Загружаем таблицу Users
                    SqlDataAdapter usersAdapter = new SqlDataAdapter("SELECT * FROM Users", connection);
                    usersAdapter.Fill(dataSet, "Users");

                    // Загружаем таблицу Orders
                    SqlDataAdapter ordersAdapter = new SqlDataAdapter("SELECT * FROM Orders", connection);
                    ordersAdapter.Fill(dataSet, "Orders");

                    // Создаем отношение между таблицами
                    DataRelation usersOrdersRelation = new DataRelation(
                        "Users_Orders",
                        dataSet.Tables["Users"].Columns["Id"],
                        dataSet.Tables["Orders"].Columns["UserId"]);

                    dataSet.Relations.Add(usersOrdersRelation);

                    Console.WriteLine("Загружено таблиц: " + dataSet.Tables.Count);
                    Console.WriteLine("Таблица Users: " + dataSet.Tables["Users"].Rows.Count + " записей");
                    Console.WriteLine("Таблица Orders: " + dataSet.Tables["Orders"].Rows.Count + " записей");
                    Console.WriteLine("Создано отношений: " + dataSet.Relations.Count);

                    // Итерируем по связанным записям
                    Console.WriteLine("\nСвязанные данные (пользователи и их заказы):");
                    Console.WriteLine(new string('-', 80));

                    foreach (DataRow userRow in dataSet.Tables["Users"].Rows)
                    {
                        Console.WriteLine("Пользователь: ID={0}, Имя='{1}', Email='{2}'",
                            userRow["Id"], userRow["Name"], userRow["Email"]);

                        // Получаем связанные заказы
                        DataRow[] orders = userRow.GetChildRows("Users_Orders");

                        if (orders.Length > 0)
                        {
                            Console.WriteLine("  Заказы пользователя:");
                            foreach (DataRow orderRow in orders)
                            {
                                Console.WriteLine("    - Заказ #{0}: Дата={1}, Сумма={2:C}, Описание='{3}'",
                                    orderRow["Id"],
                                    Convert.ToDateTime(orderRow["OrderDate"]).ToString("dd.MM.yyyy"),
                                    orderRow["TotalAmount"],
                                    orderRow["Description"]);
                            }
                        }
                        else
                        {
                            Console.WriteLine("  Нет заказов");
                        }

                        Console.WriteLine();
                    }

                    Console.WriteLine(new string('-', 80));

                    // Демонстрация навигации в обратном направлении
                    if (dataSet.Tables["Orders"].Rows.Count > 0)
                    {
                        Console.WriteLine("\nНавигация от заказа к пользователю:");
                        DataRow firstOrder = dataSet.Tables["Orders"].Rows[0];
                        DataRow parentUser = firstOrder.GetParentRow("Users_Orders");

                        Console.WriteLine("Заказ #{0} принадлежит пользователю: {1} ({2})",
                            firstOrder["Id"],
                            parentUser["Name"],
                            parentUser["Email"]);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка при загрузке DataSet: " + ex.Message);
            }
        }

        private static void CreateTestOrders()
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    // Очищаем таблицу заказов
                    using (SqlCommand clearCmd = new SqlCommand("DELETE FROM Orders", connection))
                    {
                        clearCmd.ExecuteNonQuery();
                    }

                    // Получаем ID пользователей
                    List<int> userIds = new List<int>();
                    using (SqlCommand getUsersCmd = new SqlCommand("SELECT Id FROM Users", connection))
                    using (SqlDataReader reader = getUsersCmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            userIds.Add(reader.GetInt32(0));
                        }
                    }

                    // Создаем тестовые заказы
                    if (userIds.Count > 0)
                    {
                        Random rnd = new Random();
                        string[] products = { "Ноутбук", "Телефон", "Планшет", "Наушники", "Монитор" };

                        foreach (int userId in userIds)
                        {
                            int orderCount = rnd.Next(1, 4); // 1-3 заказа на пользователя

                            for (int i = 0; i < orderCount; i++)
                            {
                                string insertOrderQuery = @"
                                INSERT INTO Orders (UserId, OrderDate, TotalAmount, Description)
                                VALUES (@UserId, @OrderDate, @TotalAmount, @Description)";

                                using (SqlCommand insertCmd = new SqlCommand(insertOrderQuery, connection))
                                {
                                    insertCmd.Parameters.AddWithValue("@UserId", userId);
                                    insertCmd.Parameters.AddWithValue("@OrderDate",
                                        DateTime.Now.AddDays(-rnd.Next(1, 30)));
                                    insertCmd.Parameters.AddWithValue("@TotalAmount",
                                        rnd.Next(1000, 50000));
                                    insertCmd.Parameters.AddWithValue("@Description",
                                        "Заказ: " + products[rnd.Next(0, products.Length)]);

                                    insertCmd.ExecuteNonQuery();
                                }
                            }
                        }

                        Console.WriteLine("Созданы тестовые заказы");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка при создании тестовых заказов: " + ex.Message);
            }
        }

        #endregion

        #region Задание 10: Обработка исключений

        private static void TestExceptionHandling()
        {
            Console.WriteLine("Тестирование обработки исключений:\n");

            // 1. Обработка SqlException
            Console.WriteLine("1. Обработка SqlException:");
            TestSqlException();

            // 2. Обработка TimeoutException
            Console.WriteLine("\n2. Обработка TimeoutException:");
            TestTimeoutException();

            // 3. Обработка InvalidOperationException
            Console.WriteLine("\n3. Обработка InvalidOperationException:");
            TestInvalidOperationException();

            // 4. Комплексная обработка
            Console.WriteLine("\n4. Комплексная обработка исключений:");
            ComprehensiveExceptionHandling();
        }

        private static void TestSqlException()
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    // Пытаемся выполнить некорректный SQL запрос
                    string invalidQuery = "SELECT * FROM NonExistentTable";

                    using (SqlCommand command = new SqlCommand(invalidQuery, connection))
                    {
                        command.ExecuteNonQuery();
                    }
                }
            }
            catch (SqlException sqlEx)
            {
                Console.WriteLine("  Поймано SqlException:");
                Console.WriteLine("  - Сообщение: " + sqlEx.Message);
                Console.WriteLine("  - Номер ошибки: " + sqlEx.Number);
                Console.WriteLine("  - Класс ошибки: " + sqlEx.Class);
                Console.WriteLine("  - Сервер: " + sqlEx.Server);
                Console.WriteLine("  - Процедура: " + sqlEx.Procedure);
                Console.WriteLine("  - Строка в коде: " + sqlEx.LineNumber);

                // Логирование ошибки
                LogException("SqlException", sqlEx);
            }
        }

        private static void TestTimeoutException()
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    // Устанавливаем очень маленькое время ожидания
                    connection.Open();

                    string longQuery = "WAITFOR DELAY '00:00:10'"; // Запрос на 10 секунд

                    using (SqlCommand command = new SqlCommand(longQuery, connection))
                    {
                        command.CommandTimeout = 2; // 2 секунды
                        command.ExecuteNonQuery();
                    }
                }
            }
            catch (SqlException sqlEx)
            {
                // В SqlException может быть включена TimeoutException
                if (sqlEx.Message.IndexOf("timeout", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    sqlEx.Message.IndexOf("timed out", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    Console.WriteLine("  Поймано исключение таймаута (в SqlException):");
                    Console.WriteLine("  - Сообщение: " + sqlEx.Message);

                    LogException("TimeoutException (в SqlException)", sqlEx);
                }
                else
                {
                    Console.WriteLine("  Другая SqlException: " + sqlEx.Message);
                }
            }
        }

        private static void TestInvalidOperationException()
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    // Не открываем соединение
                    string query = "SELECT * FROM Users";

                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        // Попытка выполнения команды без открытого соединения
                        command.ExecuteNonQuery();
                    }
                }
            }
            catch (InvalidOperationException invOpEx)
            {
                Console.WriteLine("  Поймано InvalidOperationException:");
                Console.WriteLine("  - Сообщение: " + invOpEx.Message);
                Console.WriteLine("  - Источник: " + invOpEx.Source);

                LogException("InvalidOperationException", invOpEx);
            }
        }

        private static void ComprehensiveExceptionHandling()
        {
            try
            {
                Console.WriteLine("  Выполнение комплексного теста...");

                // Создаем отдельное соединение с таймаутом
                string invalidConnectionString = @"Data Source=INVALID_SERVER;Connection Timeout=1;";

                using (SqlConnection connection = new SqlConnection(invalidConnectionString))
                {
                    connection.Open();

                    using (SqlCommand command = new SqlCommand("SELECT 1", connection))
                    {
                        command.ExecuteScalar();
                    }
                }
            }
            catch (SqlException sqlEx)
            {
                Console.WriteLine("  Обработана SqlException: " + sqlEx.Message);
                LogException("Comprehensive.SqlException", sqlEx);
            }
            catch (InvalidOperationException invOpEx)
            {
                Console.WriteLine("  Обработана InvalidOperationException: " + invOpEx.Message);
                LogException("Comprehensive.InvalidOperationException", invOpEx);
            }
            catch (Exception ex)
            {
                Console.WriteLine("  Обработано общее исключение: " + ex.Message);
                LogException("Comprehensive.GeneralException", ex);
            }
            finally
            {
                Console.WriteLine("  Блок finally выполнен (очистка ресурсов)");
            }
        }

        private static void LogException(string exceptionType, Exception ex)
        {
            // В реальном приложении здесь было бы логирование в файл или БД
            string logMessage = string.Format("[{0}] {1}: {2}\nStackTrace: {3}\n",
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                exceptionType,
                ex.Message,
                ex.StackTrace);

            Console.WriteLine("  [Логирование] Записано в лог: " + exceptionType);

            // Для демонстрации выводим в консоль
            // В реальном приложении: File.AppendAllText("error.log", logMessage);
        }

        #endregion
    }
}