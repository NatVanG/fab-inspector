using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FabInspector.Fabric
{
    internal class CrossItemPartQuery : FabricPartQuery
    {
        public CrossItemPartQuery(string fileSystemPath, IFileSystem fileSystem) : base(fileSystemPath, fileSystem)
        {
            SetParts(new Part("root", fileSystemPath, null!, PartFileSystemTypeEnum.Folder, _fileSystem, FabricPartMetadataProvider.Instance));
        }

        public override PartQueryResult Invoke(string query, Part context)
        {
            object? result = null;
            if (string.IsNullOrEmpty(query)) return PartQueryResult.FromPart(context);

            result = SearchParts(query, context);
            
            return PartQueryResult.FromValue(result);
        }
    }
}
