namespace ServisniEvidence.Connections
{
    public static class GlobalConnection
    {
        public static ConnectionConfig Config { get; } = ConnectionConfig.LoadFromEnv();
        public static UnitOfWorkFactory Factory { get; } = new UnitOfWorkFactory(Config);

        public static void Configure(ConnectionType type)
        {
            Config.Type = type;
        }
    }
}
