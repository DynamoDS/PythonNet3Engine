using DSPythonNet3;
using System.Collections;
using System.Reflection;
using System.Runtime.Loader;

namespace DSPythonNet3Tests
{
    public class WheelFolderTests
    {
        private const string Prefix = "DSPythonNet3Wheels.Resources.";

        private static readonly string[] SampleWheels =
        {
            Prefix + "numpy-2.3.4-cp311-cp311-win_amd64.whl",
            Prefix + "pillow-13.0.0-cp311-cp311-win_amd64.whl",
            Prefix + "tabulate-0.9.0-py3-none-any.whl",
        };

        private static void StartEngine()
        {
            var empty = new ArrayList();
            DSPythonNet3Evaluator.EvaluatePythonScript("OUT = 1", empty, empty);
        }

        private static Assembly GetLoadedWheelsAssembly()
        {
            var context = AssemblyLoadContext.GetLoadContext(typeof(DSPythonNet3Evaluator).Assembly);
            Assert.That(context, Is.Not.Null, "The engine assembly has no load context.");
            var wheels = context!.Assemblies.Where(x => x.GetName().Name == "DSPythonNet3Wheels").ToList();
            Assert.That(wheels, Has.Count.EqualTo(1), "The engine did not load the wheels assembly.");
            return wheels[0];
        }

        [Test]
        public void TestFolderNameIsSameForSameWheelsInAnyOrder()
        {
            var forward = DSPythonNet3Evaluator.GetWheelSetDirectoryName(SampleWheels);
            var reversed = DSPythonNet3Evaluator.GetWheelSetDirectoryName(SampleWheels.Reverse());
            Assert.That(reversed, Is.EqualTo(forward));
        }

        [Test]
        public void TestFolderNameChangesWhenAWheelVersionChanges()
        {
            var before = DSPythonNet3Evaluator.GetWheelSetDirectoryName(SampleWheels);
            var bumped = SampleWheels.Select(x => x.Replace("numpy-2.3.4", "numpy-2.3.5"));
            var after = DSPythonNet3Evaluator.GetWheelSetDirectoryName(bumped);
            Assert.That(after, Is.Not.EqualTo(before));
        }

        [Test]
        public void TestFolderNameIgnoresNonWheelResources()
        {
            var wheelsOnly = DSPythonNet3Evaluator.GetWheelSetDirectoryName(SampleWheels);
            var withExtra = DSPythonNet3Evaluator.GetWheelSetDirectoryName(SampleWheels.Append(Prefix + "notes.txt"));
            Assert.That(withExtra, Is.EqualTo(wheelsOnly));
        }

        [Test]
        public void TestFolderNameEndsWithEightHexCharacters()
        {
            var name = DSPythonNet3Evaluator.GetWheelSetDirectoryName(SampleWheels);
            Assert.That(name, Does.Match(@"^python-.+-[0-9a-f]{8}$"));
        }

        [Test]
        public void TestFolderNameSuffixForKnownWheelsIsFixed()
        {
            // Pins the hash for a fixed list (computed outside this code) so a change to the
            // hashing or the name format is noticed, because it would orphan every existing folder.
            var name = DSPythonNet3Evaluator.GetWheelSetDirectoryName(SampleWheels);
            Assert.That(name, Does.EndWith("-0adc327e"));
        }

        [Test]
        public void TestEngineUsesVersionedFolderNotLegacyFolder()
        {
            StartEngine();

            var home = Python.Included.Installer.EmbeddedPythonHome;
            // The legacy folder name has no hash suffix and may hold an older wheel set.
            Assert.That(Path.GetFileName(home), Does.Match(@"-[0-9a-f]{8}$"));
            Assert.That(File.Exists(Path.Combine(home, "python.exe")), Is.True);
        }

        [Test]
        public void TestEngineFolderMatchesHashOfEmbeddedWheels()
        {
            StartEngine();

            // Ties the folder to the wheels the engine really embeds, not to a sample list.
            var expected = DSPythonNet3Evaluator.GetWheelSetDirectoryName(GetLoadedWheelsAssembly().GetManifestResourceNames());
            Assert.That(Path.GetFileName(Python.Included.Installer.EmbeddedPythonHome), Is.EqualTo(expected));
        }

        [Test]
        public void TestPillowLoadsFromVersionedFolder()
        {
            var empty = new ArrayList();
            var file = DSPythonNet3Evaluator.EvaluatePythonScript("import PIL\nOUT = PIL.__file__", empty, empty);

            // A version check alone would pass if Pillow came from some other folder on the path.
            Assert.That(file, Is.Not.Null);
            var home = Path.GetFullPath(Python.Included.Installer.EmbeddedPythonHome).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            Assert.That(Path.GetFullPath(file.ToString()!), Does.StartWith(home).IgnoreCase);
        }
    }
}
