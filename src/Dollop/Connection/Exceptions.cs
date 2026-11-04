namespace Dollop.Connection;

public class InvalidCredentialsException : Exception
{
    public InvalidCredentialsException() : base("Invalid credentials")
    {
    }
}

public class UnsuccessfulHTTPResponseException(int code) : Exception($"Unsuccessful HTTP response: {code}");
