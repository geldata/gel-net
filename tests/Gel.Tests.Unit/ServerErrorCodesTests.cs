using Gel.Binary;
using Gel.Binary.Protocol.Common;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

namespace Gel.Tests.Unit;

[TestClass]
public class ServerErrorCodesTests
{
    // (wire code, SHOULD_RETRY, SHOULD_RECONNECT) for every code tagged in the
    // protocol error specification. The raw wire values are used here so that a
    // code missing from ServerErrorCodes is caught rather than silently skipped.
    private static readonly (uint WireCode, bool ShouldRetry, bool ShouldReconnect)[] _taggedCodes =
    {
        (0x_04_06_01_00, false, true), // IdleSessionTimeoutError
        (0x_05_03_01_00, true, false), // TransactionConflictError
        (0x_05_03_01_01, true, false), // TransactionSerializationError
        (0x_05_03_01_02, true, false), // TransactionDeadlockError
        (0x_05_03_01_03, true, false), // QueryCacheInvalidationError
        (0x_08_00_00_01, true, false), // BackendUnavailableError
        (0x_08_00_00_02, true, true), // ServerOfflineError
        (0x_08_00_00_03, true, true) // UnknownTenantError
    };

    [TestMethod]
    public void TestTaggedCodesRetryAndReconnect()
    {
        foreach (var (wireCode, shouldRetry, shouldReconnect) in _taggedCodes)
        {
            var exception = new ServerErrorException(new ProtocolError((ServerErrorCodes)wireCode));

            Assert.AreEqual(shouldRetry, exception.ShouldRetry, $"0x{wireCode:X8} ShouldRetry");
            Assert.AreEqual(shouldReconnect, exception.ShouldReconnect, $"0x{wireCode:X8} ShouldReconnect");
        }
    }

    [TestMethod]
    public void TestUntaggedCodesDontRetryOrReconnect()
    {
        foreach (var code in Enum.GetValues<ServerErrorCodes>())
        {
            var isTagged = false;

            foreach (var (wireCode, _, _) in _taggedCodes)
                isTagged |= (ServerErrorCodes)wireCode == code;

            if (isTagged)
                continue;

            var exception = new ServerErrorException(new ProtocolError(code));

            Assert.IsFalse(exception.ShouldRetry, $"{code} ShouldRetry");
            Assert.IsFalse(exception.ShouldReconnect, $"{code} ShouldReconnect");
        }
    }

    [TestMethod]
    public void TestUnknownCodeDoesntRetryOrReconnect()
    {
        var exception = new ServerErrorException(new ProtocolError((ServerErrorCodes)0x_FF_FF_FF_FF));

        Assert.IsFalse(exception.ShouldRetry);
        Assert.IsFalse(exception.ShouldReconnect);
    }

    private sealed class ProtocolError : IProtocolError
    {
        public ProtocolError(ServerErrorCodes code)
            => ErrorCode = code;

        public ErrorSeverity Severity
            => ErrorSeverity.Error;

        public ServerErrorCodes ErrorCode { get; }

        public string Message
            => "test error";

        public bool TryGetAttribute(in ushort code, out KeyValue kv)
        {
            kv = default;
            return false;
        }
    }
}
