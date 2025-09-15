using Poplar.Discovery.IlProxy;
using Poplar.Discovery.Test.ILProxy.Model;
using Poplar.Discovery.Test.ILProxy.ServiceInterface;

namespace Poplar.Discovery.Test.ILProxy
{
    public class ILProxyTest
    {
        [Fact]
        public void TestMethod1()
        {
            var client = ProxyFactory.GetInstance<IAccountService>();
            var createResult = client.Create(new AccountModel()
            {
                UserName = "lilei",
                Password = "123456",
                Email = "1@1.com",
                RegisterTime = DateTime.Now
            });
            var loginResult = client.Login("lilei", "123456");
            var updateResult = client.Update(1, new AccountModel()
            {
                Id = 1,
                Password = "456",
                Email = "hei@1.com"
            });
        }
    }
}
