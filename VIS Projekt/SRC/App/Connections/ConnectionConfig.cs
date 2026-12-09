namespace ServisniEvidence.Connections
{
    public class ConnectionConfig
    {
        public ConnectionType Type { get; set; }
        public string SqlConnectionString { get; set; } = "";
        public string JsonFilePath { get; set; } = "";

        public static ConnectionConfig LoadFromEnv()
        {
            Dictionary<string, string> values = EnvFile.Read();

            ConnectionConfig config = new ConnectionConfig();
            config.Type = Enum.Parse<ConnectionType>(values["CONNECTION_TYPE"], true);
            config.SqlConnectionString = values["SQL_CONNECTION_STRING"];
            config.JsonFilePath = values["JSON_FILE_PATH"];
            return config;
        }
    }
}
