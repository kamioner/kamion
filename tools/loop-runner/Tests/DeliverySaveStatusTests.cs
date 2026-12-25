using System;
using System.IO;
using Game.Gameplay;
using Xunit;

public sealed class DeliverySaveStatusTests
{
    [Fact]
    public void ResumeNeedsExplicitRetryAndDoesNotConfirmAWrite()
    {
        var status = new DeliverySaveStatus();
        int reads = 0;
        status.Fail("Kurs", new IOException(), () => reads++);
        status.Later(1);
        status.Tick(100);
        Assert.True(status.Pending);
        Assert.Equal(0, reads);
        status.Retry();
        Assert.Equal(1, reads);
        Assert.False(status.Pending);
        Assert.Null(status.Notice(100));
    }

    [Fact]
    public void DiskFullSuppressesSuccessAndRetriesOnlyWhenDue()
    {
        var status = new DeliverySaveStatus();
        var full = new IOException("PRIVATE", unchecked((int)0x80070070));
        int writes = 0;
        void Write()
        {
            if (++writes < 3) status.Fail("Kurs", full, Write, true);
            else status.Written(22);
        }
        status.Written(1);
        Assert.Equal("Zapisano", status.Notice(1));
        Write();
        Assert.Contains("miejsce", status.Note);
        Assert.Null(status.Notice(1));
        status.Later(2);
        for (int i = 0; i < 1000; i++) status.Tick(11);
        Assert.Equal(1, writes);
        status.Tick(12);
        Assert.Equal(2, writes);
        Assert.Equal("Kurs niezapisany", status.Notice(20));
        status.Tick(22);
        Assert.Equal(3, writes);
        Assert.Equal("Zapisano", status.Notice(22));
        Assert.False(status.Pending);
        Assert.Null(status.Notice(25));
    }

    [Fact]
    public void IdleAndDeferredTicksDoNotAllocate()
    {
        var status = new DeliverySaveStatus();
        void Loop()
        {
            for (int i = 0; i < 10000; ++i)
            {
                status.Tick(2);
                _ = status.Notice(2);
            }
        }
        Loop();
        long start = GC.GetAllocatedBytesForCurrentThread();
        Loop();
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - start);
        status.Fail("Kurs", new IOException(), null, true);
        status.Later(1);
        start = GC.GetAllocatedBytesForCurrentThread();
        Loop();
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - start);
    }
}
