namespace Dollop.API;

/// <summary>
/// Represents an exception that is thrown when invalid credentials are provided to a library provider.
/// </summary>
public class InvalidCredentialsException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="InvalidCredentialsException"/> class.
    /// </summary>
    public InvalidCredentialsException() : base("Invalid credentials")
    {
    }
}

/// <summary>
/// Represents an exception that is thrown when a library provider returns an unsuccessful HTTP response.
/// </summary>
public class UnsuccessfulHTTPResponseException(int code) : Exception($"Unsuccessful HTTP response: {code}");

/// <summary>
/// Represents an exception that is thrown when an invalid authentication method is provided to a library provider.
/// </summary>
public class InvalidAuthMethodException(string methodId) : Exception($"Invalid authentication method: {methodId}");

/// <summary>
/// Represents an exception that is thrown when a required authentication field is missing.
/// </summary>
public class MissingAuthFieldException(string fieldId) : Exception($"Missing authentication field: {fieldId}");
