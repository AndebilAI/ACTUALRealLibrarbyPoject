namespace TestRealLibrarbyPoject1;

/// <summary>A clock the tests can move, so "due today" and "late 3 days" do not depend on the real date.</summary>
public class TestClock : TimeProvider
{
    private DateTime _now;

    public TestClock(DateTime utcNow) => _now = DateTime.SpecifyKind(utcNow, DateTimeKind.Utc);

    public DateTime Now => _now;
    public void AdvanceDays(int days) => _now = _now.AddDays(days);

    public override DateTimeOffset GetUtcNow() => new(_now, TimeSpan.Zero);
}
