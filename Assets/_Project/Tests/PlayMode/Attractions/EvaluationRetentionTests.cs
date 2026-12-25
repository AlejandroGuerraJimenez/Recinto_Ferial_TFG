using System;
using System.IO;
using Fairground.View.Attractions;
using NUnit.Framework;

namespace Fairground.Tests.PlayMode.Attractions
{
    public class EvaluationRetentionTests
    {
        [Test]
        public void LimitsBlockNewSessionsWithoutModifyingExistingCaptures()
        {
            var root = new DirectoryInfo(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));
            try
            {
                Assert.That(EvaluationRetention.HasCapacity(root, 2, 5), Is.True);
                var session = root.CreateSubdirectory("capture");
                var path = Path.Combine(session.FullName, "frames.csv");
                File.WriteAllBytes(path, new byte[4]);
                Assert.That(EvaluationRetention.HasCapacity(root, 2, 5), Is.True);
                Assert.That(EvaluationRetention.HasCapacity(root, 1, 5), Is.False);
                Assert.That(EvaluationRetention.HasCapacity(root, 2, 4), Is.False);
                Assert.That(File.ReadAllBytes(path), Has.Length.EqualTo(4));
            }
            finally
            {
                root.Refresh();
                if (root.Exists) root.Delete(true);
            }
        }
    }
}
