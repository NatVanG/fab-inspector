using System;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FabInspector.Fabric
{
    internal class GenericPartQuery : FabricPartQuery
    {
        public GenericPartQuery(string fileSystemPath, IFileSystem fileSystem) : base(fileSystemPath, fileSystem)
        {
            SetParts(new Part("root", fileSystemPath, null!, PartFileSystemTypeEnum.Folder, _fileSystem, FabricPartMetadataProvider.Instance));
        }
    }
}
