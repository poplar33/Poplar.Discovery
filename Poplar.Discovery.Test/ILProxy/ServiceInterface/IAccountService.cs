using Poplar.Discovery.Test.ILProxy.Model;

namespace Poplar.Discovery.Test.ILProxy.ServiceInterface
{
    public interface IAccountService
    {
        int Create(AccountModel request);

        AccountModel Login(string username, string password);

        bool Update(int id, AccountModel model);
    }
}
