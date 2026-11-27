namespace Dollop.API;

/// <summary>
/// Represents an exception that is thrown when invalid credentials are provided to a library provider.
/// </summary>
public class InvalidCredentialsException() : Exception("Invalid credentials");

/// <summary>
/// Represents an exception that is thrown when a library provider returns an unsuccessful HTTP response.
/// </summary>
/// <param name="code">The HTTP status code of the response.</param>
public class UnsuccessfulHTTPResponseException(int code) : Exception($"Unsuccessful HTTP response: {code}");

/// <summary>
/// Represents an exception that is thrown when an invalid authentication method is provided to a library provider.
/// </summary>
/// <param name="methodId">The ID of the invalid authentication method.</param>
public class InvalidAuthMethodException(string methodId) : Exception($"Invalid authentication method: {methodId}");

/// <summary>
/// Represents an exception that is thrown when a required authentication field is missing.
/// </summary>
/// <param name="fieldId">The ID of the missing authentication field.</param>
public class MissingAuthFieldException(string fieldId) : Exception($"Missing authentication field: {fieldId}");

/// <summary>
/// Represents an exception that is thrown when an audio stream encounters an error while being downloaded.
/// </summary>
/// <param name="inner">The inner exception that caused this exception.</param>
public class StreamDownloadException(Exception inner) : Exception("Stream download failed", inner);
