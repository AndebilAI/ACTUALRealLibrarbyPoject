using RealLibrarbyPoject.Component;

namespace TestRealLibrarbyPoject1
{
    [TestClass]
    public sealed class Test1
    {
        [TestMethod]
        public void TestMethod1()
        {
        }

        [TestMethod]
        public void Test_Add()
        {
            Calculator calculator = new Calculator();
            int result = calculator.Add(2, 2);
            Assert.AreEqual(4, result);
        }
    }
}
