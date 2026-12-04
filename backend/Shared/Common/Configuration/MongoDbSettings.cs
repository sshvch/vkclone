namespace Shared.Configuration;

/// <summary>
/// Настройки подключения к MongoDB. Один класс на все сервисы,
/// чтобы не дублировать конфигурацию в четырёх проектах.
/// </summary>
public class MongoDbSettings
{
    // Адрес подключения к MongoDB.
    public string ConnectionString { get; set; } = string.Empty;
    // Имя базы, с которой работает сервис.
    public string DatabaseName { get; set; } = string.Empty;
}
