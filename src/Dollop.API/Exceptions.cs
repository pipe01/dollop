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
