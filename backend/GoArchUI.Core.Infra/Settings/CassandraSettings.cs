namespace GoArchUI.Core.Infra.Settings;

public class CassandraSettings
{
    public string[] ContactPoints { get; set; } = [];
    public int Port { get; set; } = 9042;
    public string LocalDatacenter { get; set; } = string.Empty;
    public string Keyspace { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}
