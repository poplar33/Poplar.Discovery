using Poplar.Discovery.EmitMapper;
using Poplar.Discovery.Test.EmitMapper.Model;

namespace Poplar.Discovery.Test.EmitMapper
{
    public class EmitMapperTest
    {
        [Fact]
        public void TestMethod()
        {
            int i = 0;
            double d = i;

            var carModel = new CarModel()
            {
                Id = 1,
                Brand = "问界",
                Type = "M5",
                Phone = 123456
            };

            var carDto = MapperManager.GetMapper<CarModel, CarDTO>().Map(carModel);
            Assert.NotNull(carDto);
            Assert.Equal(carModel.Id, carDto.Id);
            Assert.Equal(carModel.Brand, carDto.Brand);
            Assert.Equal(carModel.Type, carDto.Type);
            Assert.NotEqual(carModel.Phone, carDto.Phone);
        }
    }
}
