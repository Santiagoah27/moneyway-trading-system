using MoneyWay.Application.Research.Nasdaq;
using static MoneyWay.Application.Research.Nasdaq.NasdaqTargetIdentity;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqTargetIdentityTests
{
    private static DateTimeOffset T(int minute) => new DateTimeOffset(2026, 9, 1, 14, 0, 0, TimeSpan.Zero)
        .AddMinutes(minute);

    private static ExitLevel Level(string id, decimal price, int formed, bool extension = false) =>
        new(id, "M5", price, T(formed), T(formed + 10), true, "Untouched", null, extension, []);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void NearestIsV4AndExtensionDoesNotInheritAnIdAtTheSamePrice(bool buy)
    {
        var sign = buy ? 1 : -1;
        var same = 100 + 3 * sign;
        var further = 100 + 7 * sign;
        var near = Level("first", same, -20);
        var shared = Level("second", same, -10);
        var outer = Level("hh-ll", further, -25, true);
        var touched = Level("used", 100 + sign, -30, true) with { FirstContact = T(-4), Status = "Consumed" };
        var session = near with { Frame = "Session", Id = "different" };
        var study = new ExitStudy(T(0), 100, buy, "stop", 100 - 5 * sign, "active", [], null,
            [shared, touched, outer, near, session], []);
        var a = NasdaqTargetQuality.Choose(QualityPolicy.A, study, null).Selection;
        var b = NasdaqTargetQuality.Choose(QualityPolicy.B, study, null).Selection;
        Assert.Equal(new[] { "first", "second" }, a.Ids);
        Assert.Equal(same, a.Price);
        Assert.Equal(new[] { "hh-ll" }, b.Ids);
        Assert.Equal(further, b.Price);
        Assert.Equal("Mixed", Membership(a, study.Levels, T(0), T(-10)));
        Assert.Equal("Episode", Membership(a, study.Levels, T(0), T(-20)));
        Assert.Equal("Historical", Membership(b, study.Levels, T(0), T(-10)));
        var future = study with { Levels = [.. study.Levels, Level("later", 100 + sign, -5, true)] };
        Assert.Equal(a.Ids, NasdaqTargetQuality.Choose(QualityPolicy.A, future, null).Selection.Ids);
        Assert.Equal(b.Ids, NasdaqTargetQuality.Choose(QualityPolicy.B, future, null).Selection.Ids);
        Assert.Throws<InvalidDataException>(() => Membership(a, study.Levels, T(-1), T(-20)));
        Assert.Throws<InvalidDataException>(() => Membership(a, [near, shared with { FirstContact = T(0) }], T(0), T(-10)));
        Assert.Throws<InvalidDataException>(() => Membership(a, [near, session], T(0), T(-10)));
        Assert.Equal("SameReferences", Retention(["second", "first"], a.Ids, study.Levels));
        Assert.Equal("PartialOverlap", Retention(["second"], a.Ids, study.Levels));
        Assert.Equal("DifferentIntactReference", Retention(a.Ids, b.Ids, study.Levels));
        Assert.Equal("Consumed", Retention(["used"], a.Ids, study.Levels));
        Assert.Equal("Unproven", Retention(["missing"], a.Ids, study.Levels));
        Assert.Equal("NoOriginal", Retention([], a.Ids, study.Levels));
    }

    [Fact]
    public void RecoveredOpportunityMustBeTheFirstEligibleNewAttemptInTheSameEpisode()
    {
        var signal = new QualitySignal("setup", "StructuralChange", "event", T(-30), T(-15), "next",
            T(1), T(2), T(0), T(5), T(5), "m5", "sl", 90, 100, T(-10), 120, ["asia"], ["AH"], null, []);
        var initial = new ProtectionEvent(T(0), "first", "a", 102, 101, null, "Valid", [], null, null,
            true, null, "FirstUnprotected");
        var stop = new M5StructuralPivot("sl", M5StructuralPivotKind.Low, 90, T(-5), T(0), T(5), "hl", false);
        var final = new ProtectionEvent(T(5), "m5", "next", 100, 99, null, "Valid", [], stop, T(5), true,
            new(T(1), T(2), T(5), T(5), T(0), T(5), T(5), T(5), T(5)), "Eligible");
        var path = new ProtectionPath("setup", "event", "StructuralChange", M5FvgDirection.Bullish,
            T(0), [initial, final], "Eligible", T(5), null);
        VerifyAttempt(signal, path);
        Assert.Throws<InvalidDataException>(() => VerifyAttempt(signal, path with { TriggerId = "replacement" }));
        Assert.Throws<InvalidDataException>(() => VerifyAttempt(signal, path with { Key = "new" }));
        Assert.Throws<InvalidDataException>(() => VerifyAttempt(signal with { Protection = T(6) }, path));
        Assert.Throws<InvalidDataException>(() => VerifyAttempt(signal, path with { Events = [initial, final, final] }));
        Assert.Throws<InvalidDataException>(() => VerifyAttempt(signal, path with
            { Events = [initial with { Vetoes = ["Lost"] }, final] }));
    }
}
