namespace Umea.se.Toolkit.Configuration.Exceptions;

public class ConfigurationEmptyException(string key) : Exception($"Configuration [{key}] must not be empty");
