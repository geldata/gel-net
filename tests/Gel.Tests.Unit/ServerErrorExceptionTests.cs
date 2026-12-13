using Gel.Binary;
using Gel.Binary.Protocol.Common;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Text;

namespace Gel.Tests.Unit;

[TestClass]
public class ServerErrorExceptionTests
{
    private const ushort ERROR_LINE_START = 0xFFF3;
    private const ushort ERROR_LINE_END = 0xFFF6;
    private const ushort ERROR_UTF16COLUMN_START = 0xFFF5;
    private const ushort ERROR_UTF16COLUMN_END = 0xFFF8;
    private const ushort ERROR_DETAILS = 0x0002;
    private const ushort ERROR_HINT = 0x0001;

    private const string Query = "select {\n    ver := sys::get_version(),\n    unknown := .abc,\n};";

    private const string Prettified =
        "InvalidReferenceError: object type 'std::FreeObject' has no link or property 'abc'\n   |\n 3 |     unknown := .abc,\n   |                ^^^^\n";

    private static ServerErrorException CreateException(string? query, params KeyValue[] attributes)
        => new(new ProtocolError(ServerErrorCodes.InvalidReferenceError,
                "object type 'std::FreeObject' has no link or property 'abc'", attributes),
            query);

    private static KeyValue[] SourceSpan()
        => new[]
        {
            new KeyValue(ERROR_LINE_START, Encoding.UTF8.GetBytes("3")),
            new KeyValue(ERROR_LINE_END, Encoding.UTF8.GetBytes("3")),
            new KeyValue(ERROR_UTF16COLUMN_START, Encoding.UTF8.GetBytes("15")),
            new KeyValue(ERROR_UTF16COLUMN_END, Encoding.UTF8.GetBytes("19"))
        };

    private static KeyValue Details
        => new(ERROR_DETAILS, Encoding.UTF8.GetBytes("the details"));

    private static KeyValue Hint
        => new(ERROR_HINT, Encoding.UTF8.GetBytes("the hint"));

    [TestMethod]
    public void TestToStringWithoutQueryIncludesDetailsAndHint()
    {
        var exception = CreateException(null, Details, Hint);

        Assert.AreEqual(
            "InvalidReferenceError: object type 'std::FreeObject' has no link or property 'abc'\nDetails: the details\nHint: the hint",
            exception.ToString());
    }

    [TestMethod]
    public void TestToStringWithoutSourceSpanIncludesDetailsAndHint()
    {
        // runtime errors such as ConstraintViolationError don't carry a source span
        var exception = new ServerErrorException(
            new ProtocolError(ServerErrorCodes.ConstraintViolationError,
                "duplicate key value violates unique constraint", new[] {Details, Hint}),
            Query);

        Assert.AreEqual(
            "ConstraintViolationError: duplicate key value violates unique constraint\nDetails: the details\nHint: the hint",
            exception.ToString());
    }

    [TestMethod]
    public void TestToStringWithPartialSourceSpanIncludesDetailsAndHint()
    {
        var attributes = new List<KeyValue>(SourceSpan()) {Details, Hint};
        attributes.RemoveAt(2); // drop the start column

        var exception = CreateException(Query, attributes.ToArray());

        Assert.AreEqual(
            "InvalidReferenceError: object type 'std::FreeObject' has no link or property 'abc'\nDetails: the details\nHint: the hint",
            exception.ToString());
    }

    [TestMethod]
    public void TestToStringWithSourceSpanIncludesDetailsAndHint()
    {
        var attributes = new List<KeyValue>(SourceSpan()) {Details, Hint};

        var exception = CreateException(Query, attributes.ToArray());

        Assert.AreEqual(
            $"{Prettified}Details: the details\nHint: the hint",
            exception.ToString());
    }

    [TestMethod]
    public void TestToStringWithSourceSpanIncludesDetails()
    {
        var attributes = new List<KeyValue>(SourceSpan()) {Details};

        var exception = CreateException(Query, attributes.ToArray());

        Assert.AreEqual($"{Prettified}Details: the details", exception.ToString());
    }

    [TestMethod]
    public void TestToStringWithSourceSpanIncludesHint()
    {
        var attributes = new List<KeyValue>(SourceSpan()) {Hint};

        var exception = CreateException(Query, attributes.ToArray());

        Assert.AreEqual($"{Prettified}Hint: the hint", exception.ToString());
    }

    [TestMethod]
    public void TestToStringWithSourceSpanOnly()
    {
        var exception = CreateException(Query, SourceSpan());

        Assert.AreEqual(Prettified, exception.ToString());
    }

    [TestMethod]
    public void TestToStringWithoutDetailsAndHint()
    {
        Assert.AreEqual(
            "InvalidReferenceError: object type 'std::FreeObject' has no link or property 'abc'",
            CreateException(null).ToString());

        Assert.AreEqual(
            "InvalidReferenceError: object type 'std::FreeObject' has no link or property 'abc'",
            CreateException(Query).ToString());
    }

    private sealed class ProtocolError : IProtocolError
    {
        private readonly KeyValue[] _attributes;

        public ProtocolError(ServerErrorCodes errorCode, string message, KeyValue[] attributes)
        {
            ErrorCode = errorCode;
            Message = message;
            _attributes = attributes;
        }

        public ErrorSeverity Severity => ErrorSeverity.Error;

        public ServerErrorCodes ErrorCode { get; }

        public string Message { get; }

        public bool TryGetAttribute(in ushort code, out KeyValue kv)
        {
            for (var i = 0; i != _attributes.Length; i++)
            {
                if (_attributes[i].Code == code)
                {
                    kv = _attributes[i];
                    return true;
                }
            }

            kv = default;
            return false;
        }
    }
}
