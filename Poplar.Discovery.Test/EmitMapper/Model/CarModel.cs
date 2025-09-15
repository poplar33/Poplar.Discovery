namespace Poplar.Discovery.Test.EmitMapper.Model
{
    public class CarModel
    {
        public int Id { get; set; }

        public string Brand { get; set; }

        public string Type { get; set; }

        /// <summary>
        /// 类型一致才转换
        /// </summary>
        public int Phone { get; set; }
    }

    public class CarDTO
    {
        public int Id { get; set; }

        public string Brand { get; set; }

        public string Type { get; set; }

        /// <summary>
        /// 类型一致才转换
        /// </summary>
        public long Phone { get; set; }
    }
}
