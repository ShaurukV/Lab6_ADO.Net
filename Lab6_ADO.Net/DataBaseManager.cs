// DatabaseManager.cs
using System;
using System.Data;
using System.Data.SqlClient;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;
using ClassBikeLibrary;

namespace Lab6_ADO.Net
{
    public class DatabaseManager
    {
        private readonly string connectionString;

        public DatabaseManager(string connectionString)
        {
            this.connectionString = connectionString;
        }

        // Задание 0: Создание таблиц
        public async Task CreateTablesAsync()
        {
            using (var connection = new SqlConnection(connectionString))
            {
                await connection.OpenAsync();

                // Создаем таблицу Manufacturer
                var createManufacturerTable = @"
                IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Manufacturer' AND xtype='U')
                CREATE TABLE Manufacturer (
                    Id INT PRIMARY KEY IDENTITY(1,1),
                    Name NVARCHAR(100) NOT NULL,
                    Address NVARCHAR(200),
                    IsAChildCompany BIT NOT NULL
                )";

                // Создаем таблицу Bike (Product)
                var createBikeTable = @"
                IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Bike' AND xtype='U')
                CREATE TABLE Bike (
                    Id INT PRIMARY KEY IDENTITY(1,1),
                    InternalId NVARCHAR(50) NOT NULL,
                    Name NVARCHAR(100) NOT NULL,
                    SerialNumber NVARCHAR(50),
                    BikeType INT NOT NULL,
                    ManufacturerId INT NOT NULL,
                    CONSTRAINT FK_Bike_Manufacturer FOREIGN KEY (ManufacturerId) 
                    REFERENCES Manufacturer(Id) ON DELETE CASCADE
                )";

                using (var command = new SqlCommand(createManufacturerTable, connection))
                {
                    await command.ExecuteNonQueryAsync();
                }

                using (var command = new SqlCommand(createBikeTable, connection))
                {
                    await command.ExecuteNonQueryAsync();
                }

                Console.WriteLine("Таблицы успешно созданы!");
            }
        }

        // Задание 1: Асинхронное заполнение данными
        public async Task SeedDataAsync()
        {
            using (var connection = new SqlConnection(connectionString))
            {
                await connection.OpenAsync();

                // Очищаем существующие данные (опционально)
                await ClearExistingDataAsync(connection);

                // Генерация 30 производителей
                for (int i = 1; i <= 30; i++)
                {
                    var manufacturer = Manufacturer.Create(
                        name: $"Производитель {i}",
                        address: $"Адрес {i}, Город {i % 5 + 1}",
                        isChildCompany: i % 3 == 0
                    );

                    // Добавляем производителя
                    var insertManufacturer = @"
                    INSERT INTO Manufacturer (Name, Address, IsAChildCompany) 
                    OUTPUT INSERTED.Id
                    VALUES (@Name, @Address, @IsAChildCompany)";

                    int manufacturerId;

                    using (var command = new SqlCommand(insertManufacturer, connection))
                    {
                        command.Parameters.AddWithValue("@Name", manufacturer.Name);
                        command.Parameters.AddWithValue("@Address", manufacturer.Address);
                        command.Parameters.AddWithValue("@IsAChildCompany", manufacturer.IsAChildCompany);

                        manufacturerId = (int)await command.ExecuteScalarAsync();
                    }

                    // Сразу добавляем велосипед для этого производителя
                    var bike = Bike.Create(
                        id: $"BIKE-{manufacturerId}-{i}",
                        name: $"Велосипед {i}",
                        serialNumber: $"SN-{DateTime.Now:yyyyMMdd}-{i:000}",
                        bikeType: (BikeType)(i % 6) // Все типы по очереди
                    );

                    await AddBikeAsync(bike, manufacturerId);
                }

                Console.WriteLine($"Добавлено 30 производителей и 30 велосипедов!");
            }
        }

        private async Task ClearExistingDataAsync(SqlConnection connection)
        {
            // Удаляем данные в правильном порядке из-за foreign key
            using (var command = new SqlCommand("DELETE FROM Bike; DELETE FROM Manufacturer;", connection))
            {
                await command.ExecuteNonQueryAsync();
            }
        }

        // Задание 2: Добавление нового производителя
        public async Task<int> AddManufacturerAsync(Manufacturer manufacturer)
        {
            using (var connection = new SqlConnection(connectionString))
            using (var command = new SqlCommand(
                "INSERT INTO Manufacturer (Name, Address, IsAChildCompany) OUTPUT INSERTED.Id VALUES (@Name, @Address, @IsAChildCompany)",
                connection))
            {
                await connection.OpenAsync();

                command.Parameters.AddWithValue("@Name", manufacturer.Name);
                command.Parameters.AddWithValue("@Address", manufacturer.Address ?? (object)DBNull.Value);
                command.Parameters.AddWithValue("@IsAChildCompany", manufacturer.IsAChildCompany);

                return (int)await command.ExecuteScalarAsync();
            }
        }

        // Задание 2: Добавление нового велосипеда
        public async Task<int> AddBikeAsync(Bike bike, int manufacturerId)
        {
            using (var connection = new SqlConnection(connectionString))
            using (var command = new SqlCommand(
                "INSERT INTO Bike (InternalId, Name, SerialNumber, BikeType, ManufacturerId) OUTPUT INSERTED.Id VALUES (@InternalId, @Name, @SerialNumber, @BikeType, @ManufacturerId)",
                connection))
            {
                await connection.OpenAsync();

                command.Parameters.AddWithValue("@InternalId", bike.ID);
                command.Parameters.AddWithValue("@Name", bike.Name);
                command.Parameters.AddWithValue("@SerialNumber", bike.SerialNumber ?? (object)DBNull.Value);
                command.Parameters.AddWithValue("@BikeType", (int)bike.BikeType);
                command.Parameters.AddWithValue("@ManufacturerId", manufacturerId);

                return (int)await command.ExecuteScalarAsync();
            }
        }

        // Задание 3: Выборка всех велосипедов по производителю (DataTable)
        public async Task<DataTable> GetBikesByManufacturerAsync(int manufacturerId)
        {
            using (var connection = new SqlConnection(connectionString))
            using (var command = new SqlCommand(
                @"SELECT b.*, m.Name as ManufacturerName 
                  FROM Bike b 
                  INNER JOIN Manufacturer m ON b.ManufacturerId = m.Id 
                  WHERE m.Id = @ManufacturerId 
                  ORDER BY b.Name",
                connection))
            {
                command.Parameters.AddWithValue("@ManufacturerId", manufacturerId);

                var dataTable = new DataTable();
                var adapter = new SqlDataAdapter(command);

                await Task.Run(() => adapter.Fill(dataTable));

                return dataTable;
            }
        }

        // Задание 3: Выборка всех велосипедов по производителю (список объектов)
        public async Task<List<Bike>> GetBikesByManufacturerAsObjectsAsync(int manufacturerId)
        {
            var bikes = new List<Bike>();

            using (var connection = new SqlConnection(connectionString))
            using (var command = new SqlCommand(
                @"SELECT b.InternalId, b.Name, b.SerialNumber, b.BikeType 
                  FROM Bike b 
                  WHERE b.ManufacturerId = @ManufacturerId",
                connection))
            {
                command.Parameters.AddWithValue("@ManufacturerId", manufacturerId);

                await connection.OpenAsync();

                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        var bike = Bike.Create(
                            id: reader["InternalId"].ToString(),
                            name: reader["Name"].ToString(),
                            serialNumber: reader["SerialNumber"].ToString(),
                            bikeType: (BikeType)Convert.ToInt32(reader["BikeType"])
                        );

                        bikes.Add(bike);
                    }
                }
            }

            return bikes;
        }

        // Метод для получения всех производителей
        public async Task<DataTable> GetAllManufacturersAsync()
        {
            using (var connection = new SqlConnection(connectionString))
            using (var command = new SqlCommand(
                "SELECT Id, Name, Address, IsAChildCompany FROM Manufacturer ORDER BY Name",
                connection))
            {
                var dataTable = new DataTable();
                var adapter = new SqlDataAdapter(command);

                await Task.Run(() => adapter.Fill(dataTable));

                return dataTable;
            }
        }

        // Метод для получения производителя по ID
        public async Task<Manufacturer> GetManufacturerByIdAsync(int id)
        {
            using (var connection = new SqlConnection(connectionString))
            using (var command = new SqlCommand(
                "SELECT Name, Address, IsAChildCompany FROM Manufacturer WHERE Id = @Id",
                connection))
            {
                command.Parameters.AddWithValue("@Id", id);

                await connection.OpenAsync();

                using (var reader = await command.ExecuteReaderAsync())
                {
                    if (await reader.ReadAsync())
                    {
                        return Manufacturer.Create(
                            name: reader["Name"].ToString(),
                            address: reader["Address"].ToString(),
                            isChildCompany: Convert.ToBoolean(reader["IsAChildCompany"])
                        );
                    }
                }
            }

            return null;
        }
    }
}