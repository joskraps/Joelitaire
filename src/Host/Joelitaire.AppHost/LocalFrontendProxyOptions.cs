internal sealed record LocalFrontendProxyOptions(string Certificate, string PrivateKey, bool ShareIisPort,
    string ListenUrl = "https://localhost:443", string Destination = "https://localhost:5174/");
