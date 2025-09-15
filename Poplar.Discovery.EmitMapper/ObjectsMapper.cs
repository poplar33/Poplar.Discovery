namespace Poplar.Discovery.EmitMapper
{
    public class ObjectsMapper<TFrom, TTo>
    {
        private readonly ObjectsMapperBaseImpl _mapperImpl;

        internal ObjectsMapper(ObjectsMapperBaseImpl impl)
        {
            this._mapperImpl = impl;
        }

        public TTo Map(TFrom from)
        {
            return (TTo)this._mapperImpl.Map(from);
        }
    }
}