namespace Shared.Configuration;

/// <summary>
/// Настройки подключения к MongoDB. Один класс на все сервисы,
/// чтобы не дублировать конфигурацию в четырёх проектах.
/// </summary>
public class MongoDbSettings
{
    public string ConnectionString { get; set; } = string.Empty;
    public string DatabaseName { get; set; } = string.Empty;
}
