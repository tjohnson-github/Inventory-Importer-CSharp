using LibInventoryImport;
using System;
using System.Collections.Generic;
using System.Text;

namespace InventoryImportTests
{
    [TestClass]
    [DeploymentItem("TestFiles")]
    public class FilenameTest
    {
        [TestMethod]
        public void GuessesCorrectly()
        {
            Importer importer = TestUtil.CreateImporter();
            FilenameUtil.GuessMappingParameters(importer, "aret-345345_jkfgjk-14", out Department department, out Vendor vendor, out string vendorName);

            Assert.AreEqual("aret", vendorName);
            Assert.AreEqual("ARETT", vendor.NAM);
            Assert.AreEqual(14, (int)department);
        }
    }
}
