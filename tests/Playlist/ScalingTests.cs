using System.Diagnostics;
using LunaPlayer.Playlist;

namespace LunaPlayer.Tests.Playlist;

[TestClass, DoNotParallelize, TestCategory("Unit")]
public sealed class ScalingTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow(false, false)]
    [DataRow(true, false)]
    [DataRow(false, true)]
    [DataRow(true, true)]
    public void NavigationAndIdentityReadsDoNotAllocateInProportionToPlaylistSize(bool shuffle, bool marked)
    {
        long maximumAllocated = 0;
        foreach (var count in new[] { 128, 32768 })
        {
            var state = new PlaylistState();
            state.OpenFiles(Enumerable.Range(0, count).Select(index => $"file-{index}.wav"));
            if (marked) state.ToggleCurrentMarked();
            if (shuffle) state.ToggleShuffle();
            _ = state.SourceIdentity;
            _ = state.Items[0];
            _ = state.MarkedCount;
            _ = state.AreAllMarked;
            state.MoveNext(true);
            var before = GC.GetAllocatedBytesForCurrentThread();
            var watch = Stopwatch.StartNew();
            for (var index = 0; index < 100; index++)
            {
                state.MoveNext(true);
                _ = state.SourceIdentity;
                _ = state.Items[state.CurrentIndex];
                _ = state.PeekNext(true);
                _ = state.MarkedCount;
                _ = state.AreAllMarked;
            }
            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            TestContext.WriteLine($"count={count}, shuffle={shuffle}, marked={marked}, elapsed={watch.Elapsed.TotalMilliseconds:F2}ms, allocated={allocated}");
            Assert.AreEqual(marked ? 1 : 0, state.MarkedCount);
            maximumAllocated = Math.Max(maximumAllocated, allocated);
        }
        Assert.IsLessThan(65536L, maximumAllocated, "Steady navigation copied or rebuilt the playlist.");
    }

    [TestMethod]
    public void CachedSourcesAndMarksFollowPlaylistEdits()
    {
        var state = new PlaylistState();
        state.OpenFiles(["one.wav", "two.wav", "one.wav"]);
        var original = state.Sources;
        var identity = state.SourceIdentity;
        Assert.HasCount(2, state.SourceFiles);
        Assert.IsTrue(state.ContainsSource("ONE.wav"));
        state.ToggleCurrentMarked();
        Assert.AreEqual(1, state.MarkedCount);
        state.Append("three.wav", false);
        Assert.AreNotEqual(identity, state.SourceIdentity);
        Assert.HasCount(3, original);
        Assert.HasCount(4, state.Sources);
        Assert.HasCount(3, state.SourceFiles);
        Assert.IsTrue(state.ContainsSource("three.wav"));
        state.ReplaceCurrent("renamed.wav");
        Assert.IsFalse(state.ContainsSource("one.wav"));
        Assert.IsTrue(state.ContainsSource("renamed.wav"));
        Assert.AreEqual(1, state.MarkedCount);
        state.RemovePaths(["renamed.wav"]);
        Assert.AreEqual(0, state.MarkedCount);
        Assert.HasCount(2, state.SourceFiles);
        state.ToggleAllMarked();
        Assert.IsTrue(state.AreAllMarked);
        state.Append("four.wav", false);
        Assert.AreEqual(2, state.MarkedCount);
        Assert.IsFalse(state.AreAllMarked);
        state.ClearAll();
        Assert.IsEmpty(state.SourceFiles);
        Assert.IsEmpty(state.Sources);
        Assert.IsFalse(state.ContainsSource("four.wav"));
        Assert.AreEqual(0, state.MarkedCount);
    }

    [TestMethod]
    public void ShuffledViewAndPositionsFollowInsertionsRemovalAndChapterExpansion()
    {
        var state = new PlaylistState();
        state.OpenFiles(["book.wav", "other.wav", "last.wav"]);
        state.ToggleShuffle();
        var view = state.Items;
        state.Append("appended.wav", false);
        Assert.HasCount(4, view);
        state.Insert(["inserted.wav"], true);
        state.RemovePaths(["other.wav"]);
        state.SetChapters("book.wav", [new(0, "One", 0, 1), new(1, "Two", 1, 2)], 0);
        state.SetAudiobookMode(true, 0);
        Assert.HasCount(5, view);
        var expected = view.Select(item => item.Id).ToArray();
        Assert.HasCount(expected.Length, expected.Distinct().ToArray());
        for (var index = 0; index < expected.Length; index++)
        {
            state.GoToIndex(index);
            Assert.AreEqual(expected[index], state.CurrentItem!.Id);
            Assert.AreEqual(expected[(index + 1) % expected.Length], state.PeekNext(true)!.Id);
            Assert.IsTrue(state.MoveNext(true));
            Assert.AreEqual(expected[(index + 1) % expected.Length], state.CurrentItem!.Id);
            Assert.IsTrue(state.MovePrevious(true));
            Assert.AreEqual(expected[index], state.CurrentItem!.Id);
        }
    }
}
