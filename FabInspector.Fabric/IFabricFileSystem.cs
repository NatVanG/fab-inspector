using System;
using System.Collections.Generic;
using System.IO;

namespace FabInspector.Fabric
{
    /// <summary>
    /// Abstraction for file system operations to enable in-memory and physical file system support
    /// </summary>
    public interface IFabricFileSystem : IFileSystem
    {
        /// <summary>
        /// Gets the collection of Fabric item types to handle when scanning for Fabric items. If null or empty, all items will be returned.
        /// </summary>
        IEnumerable<string>? ScopedItemTypes { get; set; }

        /// <summary>
        /// Gets all fabric items in a directory
        /// </summary>
        /// <param name="path">The path to the directory</param>
        IEnumerable<FabricItem> GetFabricItems(string path);

    }
}
