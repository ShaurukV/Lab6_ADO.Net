using System;
using System.Data;
using System.Data.SqlClient;
using System.Threading.Tasks;
using ClassBikeLibrary;

namespace Lab6_ADO.Net
{
    class Program
    {
        private static DatabaseManager dbManager;
        private static string connectionString = "Server=(localdb)\\MSSQLLocalDB;Integrated Security=true;";

        static async Task Main(string[] args)
        {
            Console.Title = "ADO.NET - Управление базой данных велосипедов";

            // Сначала создаем базу данных
            await CreateDatabaseIfNotExists();

            // Теперь подключаемся к конкретной базе данных
            dbManager = new DatabaseManager(connectionString + "Database=BikeDatabase;");

            bool exit = false;

            while (!exit)
            {
                Console.Clear();
                Console.WriteLine("=== ADO.NET - Управление Базой Данных ===");
                Console.WriteLine("1. Инициализация таблиц");
                Console.WriteLine("2. Просмотр всех производителей");
                Console.WriteLine("3. Просмотр всех велосипедов");
                Console.WriteLine("4. Добавить производителя");
                Console.WriteLine("5. Добавить велосипед");
                Console.WriteLine("6. Найти велосипеды по производителю");
                Console.WriteLine("7. Тестовое заполнение (30 записей)");
                Console.WriteLine("8. Удалить все данные");
                Console.WriteLine("0. Выход");
                Console.Write("\nВыберите действие: ");

                string input = Console.ReadLine();

                switch (input)
                {
                    case "1":
                        await InitializeDatabase();
                        break;
                    case "2":
                        await ViewAllManufacturers();
                        break;
                    case "3":
                        await ViewAllBikes();
                        break;
                    case "4":
                        await AddManufacturer();
                        break;
                    case "5":
                        await AddBike();
                        break;
                    case "6":
                        await SearchBikesByManufacturer();
                        break;
                    case "7":
                        await SeedTestData();
                        break;
                    case "8":
                        await ClearAllData();
                        break;
                    case "0":
                        exit = true;
                        Console.WriteLine("\nВыход из программы...");
                        break;
                    default:
                        Console.WriteLine("\nНеверный выбор!");
                        break;
                }

                if (!exit)
                {
                    Console.WriteLine("\nНажмите любую клавишу для продолжения...");
                    Console.ReadKey();
                }
            }
        }

        static async Task CreateDatabaseIfNotExists()
        {
            try
            {
                using (var connection = new SqlConnection(connectionString))
                {
                    await connection.OpenAsync();

                    // Проверяем, существует ли база данных
                    string checkDbQuery = @"
                    IF NOT EXISTS (SELECT * FROM sys.databases WHERE name = 'BikeDatabase')
                    BEGIN
                        CREATE DATABASE BikeDatabase;
                        PRINT 'База данных BikeDatabase создана успешно.';
                    END
                    ELSE
                    BEGIN
                        PRINT 'База данных BikeDatabase уже существует.';
                    END";

                    using (var command = new SqlCommand(checkDbQuery, connection))
                    {
                        await command.ExecuteNonQueryAsync();
                        Console.WriteLine("База данных готова к использованию.");
                    }
                }
            }
            catch (SqlException ex)
            {
                Console.WriteLine($"SQL Ошибка: {ex.Message}");
                Console.WriteLine("Проверьте, установлен ли LocalDB.");
                Console.WriteLine("Установите SQL Server LocalDB или измените строку подключения.");
                Console.ReadKey();
                Environment.Exit(1);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка: {ex.Message}");
                Console.ReadKey();
                Environment.Exit(1);
            }
        }

        static async Task InitializeDatabase()
        {
            Console.Clear();
            Console.WriteLine("=== Инициализация таблиц ===\n");

            try
            {
                Console.WriteLine("Создание таблиц...");
                await dbManager.CreateTablesAsync();
                Console.WriteLine("Таблицы успешно созданы!");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка: {ex.Message}");
            }
        }

        static async Task ViewAllManufacturers()
        {
            Console.Clear();
            Console.WriteLine("=== Все производители ===\n");

            try
            {
                var manufacturers = await dbManager.GetAllManufacturersAsync();

                if (manufacturers.Rows.Count == 0)
                {
                    Console.WriteLine("В базе данных нет производителей.");
                    return;
                }

                Console.WriteLine($"Найдено производителей: {manufacturers.Rows.Count}\n");
                Console.WriteLine("ID | Название | Адрес | Тип компании");
                Console.WriteLine(new string('-', 60));

                foreach (DataRow row in manufacturers.Rows)
                {
                    var type = Convert.ToBoolean(row["IsAChildCompany"]) ? "Дочерняя" : "Основная";
                    Console.WriteLine($"{row["Id"]} | {row["Name"]} | {row["Address"]} | {type}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка: {ex.Message}");
            }
        }

        static async Task ViewAllBikes()
        {
            Console.Clear();
            Console.WriteLine("=== Все велосипеды ===\n");

            try
            {
                var manufacturers = await dbManager.GetAllManufacturersAsync();

                if (manufacturers.Rows.Count == 0)
                {
                    Console.WriteLine("В базе данных нет велосипедов.");
                    return;
                }

                int totalBikes = 0;

                foreach (DataRow manufacturerRow in manufacturers.Rows)
                {
                    int manufacturerId = Convert.ToInt32(manufacturerRow["Id"]);
                    var bikes = await dbManager.GetBikesByManufacturerAsync(manufacturerId);

                    if (bikes.Rows.Count > 0)
                    {
                        Console.WriteLine($"\nПроизводитель: {manufacturerRow["Name"]}");
                        Console.WriteLine("ID | Название | Серийный номер | Тип");
                        Console.WriteLine(new string('-', 50));

                        foreach (DataRow bikeRow in bikes.Rows)
                        {
                            var bikeType = (BikeType)Convert.ToInt32(bikeRow["BikeType"]);
                            Console.WriteLine($"{bikeRow["Id"]} | {bikeRow["Name"]} | {bikeRow["SerialNumber"]} | {bikeType}");
                            totalBikes++;
                        }
                    }
                }

                if (totalBikes == 0)
                {
                    Console.WriteLine("В базе данных нет велосипедов.");
                }
                else
                {
                    Console.WriteLine($"\nВсего велосипедов в базе: {totalBikes}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка: {ex.Message}");
            }
        }

        static async Task AddManufacturer()
        {
            Console.Clear();
            Console.WriteLine("=== Добавление производителя ===\n");

            try
            {
                Console.Write("Введите название производителя: ");
                string name = Console.ReadLine();

                if (string.IsNullOrWhiteSpace(name))
                {
                    Console.WriteLine("Название не может быть пустым!");
                    return;
                }

                Console.Write("Введите адрес производителя: ");
                string address = Console.ReadLine();

                Console.Write("Это дочерняя компания? (да/нет): ");
                string isChildInput = Console.ReadLine().ToLower();
                bool isChildCompany = isChildInput == "да" || isChildInput == "yes" || isChildInput == "y" || isChildInput == "1";

                var manufacturer = Manufacturer.Create(name, address, isChildCompany);
                int id = await dbManager.AddManufacturerAsync(manufacturer);

                Console.WriteLine($"\nПроизводитель успешно добавлен с ID: {id}");
                Console.WriteLine($"Название: {name}");
                Console.WriteLine($"Адрес: {address}");
                Console.WriteLine($"Тип: {(isChildCompany ? "Дочерняя компания" : "Основная компания")}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\nОшибка при добавлении производителя: {ex.Message}");
            }
        }

        static async Task AddBike()
        {
            Console.Clear();
            Console.WriteLine("=== Добавление велосипеда ===\n");

            try
            {
                var manufacturers = await dbManager.GetAllManufacturersAsync();

                if (manufacturers.Rows.Count == 0)
                {
                    Console.WriteLine("Сначала добавьте производителя!");
                    return;
                }

                Console.WriteLine("Существующие производители:");
                Console.WriteLine("ID | Название");
                Console.WriteLine(new string('-', 30));

                foreach (DataRow row in manufacturers.Rows)
                {
                    Console.WriteLine($"{row["Id"]} | {row["Name"]}");
                }

                Console.Write("\nВведите ID производителя: ");
                if (!int.TryParse(Console.ReadLine(), out int manufacturerId))
                {
                    Console.WriteLine("Неверный формат ID!");
                    return;
                }

                var manufacturer = await dbManager.GetManufacturerByIdAsync(manufacturerId);
                if (manufacturer == null)
                {
                    Console.WriteLine($"Производитель с ID {manufacturerId} не найден!");
                    return;
                }

                Console.WriteLine($"\nВыбран производитель: {manufacturer.Name}");

                Console.Write("\nВведите внутренний ID велосипеда: ");
                string internalId = Console.ReadLine();

                if (string.IsNullOrWhiteSpace(internalId))
                {
                    Console.WriteLine("Внутренний ID не может быть пустым!");
                    return;
                }

                Console.Write("Введите название велосипеда: ");
                string name = Console.ReadLine();

                if (string.IsNullOrWhiteSpace(name))
                {
                    Console.WriteLine("Название не может быть пустым!");
                    return;
                }

                Console.Write("Введите серийный номер: ");
                string serialNumber = Console.ReadLine();

                Console.WriteLine("\nДоступные типы велосипедов:");
                Console.WriteLine("0 - Mountain");
                Console.WriteLine("1 - City");
                Console.WriteLine("2 - Road");
                Console.WriteLine("3 - Hybrid");
                Console.WriteLine("4 - Electric");
                Console.WriteLine("5 - BMX");

                Console.Write("Выберите тип (0-5): ");
                if (!int.TryParse(Console.ReadLine(), out int typeNum) || typeNum < 0 || typeNum > 5)
                {
                    Console.WriteLine("Неверный тип велосипеда!");
                    return;
                }

                var bikeType = (BikeType)typeNum;
                var bike = Bike.Create(internalId, name, serialNumber, bikeType);

                int bikeId = await dbManager.AddBikeAsync(bike, manufacturerId);

                Console.WriteLine($"\nВелосипед успешно добавлен с ID: {bikeId}");
                Console.WriteLine($"Название: {name}");
                Console.WriteLine($"Серийный номер: {serialNumber}");
                Console.WriteLine($"Тип: {bikeType}");
                Console.WriteLine($"Производитель: {manufacturer.Name}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\nОшибка при добавлении велосипеда: {ex.Message}");
            }
        }

        static async Task SearchBikesByManufacturer()
        {
            Console.Clear();
            Console.WriteLine("=== Поиск велосипедов по производителю ===\n");

            try
            {
                var manufacturers = await dbManager.GetAllManufacturersAsync();

                if (manufacturers.Rows.Count == 0)
                {
                    Console.WriteLine("В базе данных нет производителей.");
                    return;
                }

                Console.WriteLine("Доступные производители:");
                Console.WriteLine("ID | Название | Адрес");
                Console.WriteLine(new string('-', 50));

                foreach (DataRow row in manufacturers.Rows)
                {
                    Console.WriteLine($"{row["Id"]} | {row["Name"]} | {row["Address"]}");
                }

                Console.Write("\nВведите ID производителя: ");
                if (!int.TryParse(Console.ReadLine(), out int manufacturerId))
                {
                    Console.WriteLine("Неверный формат ID!");
                    return;
                }

                var manufacturer = await dbManager.GetManufacturerByIdAsync(manufacturerId);
                if (manufacturer == null)
                {
                    Console.WriteLine($"Производитель с ID {manufacturerId} не найден!");
                    return;
                }

                Console.WriteLine($"\nПроизводитель: {manufacturer.Name}");
                Console.WriteLine($"Адрес: {manufacturer.Address}");
                Console.WriteLine($"Тип: {(manufacturer.IsAChildCompany ? "Дочерняя компания" : "Основная компания")}");

                var bikes = await dbManager.GetBikesByManufacturerAsync(manufacturerId);

                if (bikes.Rows.Count == 0)
                {
                    Console.WriteLine("\nУ этого производителя нет велосипедов.");
                    return;
                }

                Console.WriteLine($"\nНайдено велосипедов: {bikes.Rows.Count}");
                Console.WriteLine("ID | Название | Серийный номер | Тип");
                Console.WriteLine(new string('-', 50));

                foreach (DataRow bikeRow in bikes.Rows)
                {
                    var bikeType = (BikeType)Convert.ToInt32(bikeRow["BikeType"]);
                    Console.WriteLine($"{bikeRow["Id"]} | {bikeRow["Name"]} | {bikeRow["SerialNumber"]} | {bikeType}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка: {ex.Message}");
            }
        }

        static async Task SeedTestData()
        {
            Console.Clear();
            Console.WriteLine("=== Тестовое заполнение базы данных ===\n");

            try
            {
                Console.WriteLine("Добавление 30 производителей и 30 велосипедов...");
                await dbManager.SeedDataAsync();
                Console.WriteLine("Тестовые данные успешно добавлены!");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка: {ex.Message}");
            }
        }

        static async Task ClearAllData()
        {
            Console.Clear();
            Console.WriteLine("=== Удаление всех данных ===\n");

            Console.WriteLine("ВНИМАНИЕ: Все данные будут удалены без возможности восстановления!");
            Console.Write("Вы уверены? (да/нет): ");

            string confirmation = Console.ReadLine().ToLower();

            if (confirmation != "да" && confirmation != "yes" && confirmation != "y")
            {
                Console.WriteLine("Операция отменена.");
                return;
            }

            try
            {
                using (var connection = new SqlConnection(connectionString + "Database=BikeDatabase;"))
                {
                    await connection.OpenAsync();

                    // Отключаем foreign key constraints
                    using (var command = new SqlCommand("EXEC sp_MSforeachtable 'ALTER TABLE ? NOCHECK CONSTRAINT ALL'", connection))
                    {
                        await command.ExecuteNonQueryAsync();
                    }

                    // Удаляем данные
                    using (var command = new SqlCommand("EXEC sp_MSforeachtable 'DELETE FROM ?'", connection))
                    {
                        int rowsAffected = await command.ExecuteNonQueryAsync();
                        Console.WriteLine($"Удалено записей: {rowsAffected}");
                    }

                    // Включаем foreign key constraints обратно
                    using (var command = new SqlCommand("EXEC sp_MSforeachtable 'ALTER TABLE ? WITH CHECK CHECK CONSTRAINT ALL'", connection))
                    {
                        await command.ExecuteNonQueryAsync();
                    }

                    Console.WriteLine("Все данные успешно удалены!");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка: {ex.Message}");
            }
        }
    }
}