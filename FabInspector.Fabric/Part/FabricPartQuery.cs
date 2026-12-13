namespace FabInspector.Fabric
{
    internal class FabricPartQuery : BasePartQuery
    {
        protected FabricPartQuery(string fileSystemPath, IFileSystem fileSystem)
            : base(fileSystemPath, fileSystem)
        {
        }

        public Part Platform(Part context)
        {
            return Part.Flatten(TopParent(context))
                .Where(part => part.PartFileSystemType == PartFileSystemTypeEnum.File
                    && part.FileSystemName.EndsWith(".platform"))
                .Single();
        }
    }
}
