using RealLibrarbyPoject.Models;
using RealLibrarbyPoject.Services;

namespace TestRealLibrarbyPoject1;

public abstract class MemberTestBase
{
    protected FakeMemberStore Store = null!;
    protected MemberService Service = null!;

    [TestInitialize]
    public void Setup()
    {
        Store = new FakeMemberStore();
        Service = new MemberService(Store);
    }

    protected static AddMemberInput Input(string? first = "Žan", string? last = "Čebelar",
        string? email = "zan.cebelar@example.com", string? phone = "+386 40 123 456") =>
        new() { FirstName = first, LastName = last, Email = email, Phone = phone };
}