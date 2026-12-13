using Gel.Binary.Protocol.Common;
using System.Text;

namespace Gel;

/// <summary>
///     Represents an exception that was caused by an error from Gel.
/// </summary>
public sealed class ServerErrorException : GelException
{
    private const ushort ERROR_LINE_START = 0xFFF3;
    private const ushort ERROR_LINE_END = 0xFFF6;
    private const ushort ERROR_UTF16COLUMN_START = 0xFFF5;
    private const ushort ERROR_UTF16COLUMN_END = 0xFFF8;
    private const ushort ERROR_DETAILS = 0x0002;
    private const ushort ERROR_TRACEBACK = 0x0101;
    private const ushort ERROR_HINT = 0x0001;

    internal IProtocolError ErrorResponse;

    /// <summary>
    ///     Constructs a new <see cref="ServerErrorException" /> with the specified
    ///     <see cref="IProtocolError" />.
    /// </summary>
    /// <param name="error">
    ///     The <see cref="IProtocolError" /> which
    ///     caused this exception to be thrown.
    /// </param>
    internal ServerErrorException(IProtocolError error)
        : base(error.Message,
            typeof(ServerErrorCodes).GetField(error.ErrorCode.ToString())
                ?.IsDefined(typeof(ShouldRetryAttribute), false) ?? false,
            typeof(ServerErrorCodes).GetField(error.ErrorCode.ToString())
                ?.IsDefined(typeof(ShouldReconnectAttribute), false) ?? false)
    {
        if (error.TryGetAttribute(ERROR_DETAILS, out var kv))
            Details = Encoding.UTF8.GetString(kv.Value);

        if (error.TryGetAttribute(ERROR_TRACEBACK, out kv))
            ServerTraceBack = Encoding.UTF8.GetString(kv.Value);

        if (error.TryGetAttribute(ERROR_HINT, out kv))
            Hint = Encoding.UTF8.GetString(kv.Value);

        ErrorResponse = error;
    }

    /// <summary>
    ///     Constructs a new <see cref="ServerErrorException" /> with the specified
    ///     <see cref="IProtocolError" /> and query string.
    /// </summary>
    /// <param name="error">
    ///     The <see cref="IProtocolError" /> which
    ///     caused this exception to be thrown.
    /// </param>
    /// <param name="query">The query that caused this error to be thrown.</param>
    internal ServerErrorException(IProtocolError error, string? query)
        : this(error)
    {
        Query = query;
    }

    /// <summary>
    ///     Gets the details related to the error.
    /// </summary>
    public string? Details { get; }

    /// <summary>
    ///     Gets the server traceback log for the error.
    /// </summary>
    public string? ServerTraceBack { get; }

    /// <summary>
    ///     Gets the hint for the error.
    /// </summary>
    public string? Hint { get; }

    /// <summary>
    ///     Gets the query that caused this error.
    /// </summary>
    public string? Query { get; }

    /// <summary>
    ///     Gets the server error code.
    /// </summary>
    public ServerErrorCodes ErrorCode
        => ErrorResponse.ErrorCode;

    /// <summary>
    ///     Formats the error, followed by its details and hint when the server supplied them.
    ///     If the error was a result of a bad query string and the server reported the position
    ///     of the error within it, the relevant part of the query is pretty-printed in between.
    /// </summary>
    /// <returns></returns>
    public override string ToString()
    {
        var errorMessage = new StringBuilder($"{ErrorResponse.ErrorCode}: {ErrorResponse.Message}");

        AppendSourceSpan(errorMessage);
        AppendField(errorMessage, "Details", Details);
        AppendField(errorMessage, "Hint", Hint);

        return errorMessage.ToString();
    }

    /// <summary>
    ///     Appends the pretty-printed source span of the error within <see cref="Query" />;
    ///     appends nothing if there is no query or the server didn't report the position.
    /// </summary>
    private void AppendSourceSpan(StringBuilder errorMessage)
    {
        if (Query is null ||
            !ErrorResponse.TryGetAttribute(ERROR_LINE_START, out var lineStart) ||
            !ErrorResponse.TryGetAttribute(ERROR_LINE_END, out var lineEnd) ||
            !ErrorResponse.TryGetAttribute(ERROR_UTF16COLUMN_START, out var columnStart) ||
            !ErrorResponse.TryGetAttribute(ERROR_UTF16COLUMN_END, out var columnEnd))
        {
            return;
        }

        var lines = Query.Split("\n");

        var lineNoWidth = lineEnd.ToString().Length;

        errorMessage.Append('\n');

        errorMessage.Append("|".PadLeft(lineNoWidth + 3) + "\n");

        var lineStartInt = lineStart.ToInt();
        var lineEndInt = lineEnd.ToInt();
        var colStartInt = columnStart.ToInt();
        var colEndInt = columnEnd.ToInt();

        for (var i = lineStartInt; i < lineEndInt + 1; i++)
        {
            var line = lines[i - 1];
            var start = i == lineStartInt ? colStartInt : 0;
            var end = i == lineEndInt ? colEndInt : line.Length;
            errorMessage.Append($" {i.ToString().PadLeft(lineNoWidth)} | {line}\n");
            errorMessage.Append($"{"|".PadLeft(lineNoWidth + 3)} {"".PadLeft(end - start, '^').PadLeft(end)}\n");
        }
    }

    /// <summary>
    ///     Appends <paramref name="name" /> and <paramref name="value" /> on a new line;
    ///     appends nothing if <paramref name="value" /> is null.
    /// </summary>
    private static void AppendField(StringBuilder errorMessage, string name, string? value)
    {
        if (value is null)
            return;

        // the source span block already ends with a line break
        if (errorMessage.Length > 0 && errorMessage[^1] != '\n')
            errorMessage.Append('\n');

        errorMessage.Append($"{name}: {value}");
    }
}
