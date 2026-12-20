using System;
using System.IO;
using System.Xml.Serialization;
using Fairground.Model.Attractions.RollerCoaster;
using NUnit.Framework;
using UnityEngine;

namespace Fairground.Tests.EditMode.Attractions.RollerCoaster
{
    public sealed class TrackStoreTests
    {
        static readonly XmlSerializer Codec = new XmlSerializer(typeof(TrackData));

        static string Encode(TrackData data)
        {
            using var writer = new StringWriter();
            Codec.Serialize(writer, data);
            return writer.ToString();
        }

        static TrackData Decode(string text)
        {
            using var reader = new StringReader(text);
            return (TrackData)Codec.Deserialize(reader);
        }

        static TrackEditor CustomValid()
        {
            var editor = new TrackEditor();
            Assert.IsTrue(editor.Demo());
            Assert.IsTrue(editor.Move(0, new System.Numerics.Vector3(-25.35f, 4.15f, 18.25f)), editor.Error);
            Assert.IsTrue(editor.Build().Valid);
            return editor;
        }

        static void Cleanup(string path)
        {
            foreach (var suffix in new[] { "", ".bak", ".tmp", ".recovered", ".recovered.bak", ".recovered.tmp" })
                File.Delete(path + suffix);
        }

        [Test]
        public void InvalidTemporaryFileCannotReplaceCommittedDesign()
        {
            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            try
            {
                var store = new TrackStore(path, Encode, Decode);
                var editor = new TrackEditor();
                editor.Demo();
                Assert.IsTrue(store.Save(editor), store.Error);
                var original = File.ReadAllText(path);
                editor.Reopen();
                var interrupted = new TrackStore(path, _ => "<truncated>", Decode);
                Assert.IsFalse(interrupted.Save(editor));
                Assert.IsNotEmpty(interrupted.Error);
                Assert.AreEqual(original, File.ReadAllText(path));
                Assert.IsTrue(store.Load(editor));
                Assert.IsTrue(editor.Closed);
            }
            finally { Cleanup(path); }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void RecoveryPreservesUnreadablePrimary(bool newerVersion)
        {
            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            try
            {
                var store = new TrackStore(path, Encode, Decode);
                var editor = new TrackEditor();
                editor.Demo();
                Assert.IsTrue(store.Save(editor), store.Error);
                editor.Reopen();
                Assert.IsTrue(store.Save(editor), store.Error);
                var data = editor.Export();
                data.version++;
                string invalid = newerVersion ? Encode(data) : "invalid";
                File.WriteAllText(path, invalid);
                Assert.IsTrue(store.Load(editor), store.Error);
                Assert.IsNotEmpty(store.Error);
                Assert.IsTrue(editor.Closed);
                editor.Remove(2);
                Assert.IsTrue(store.Save(editor), store.Error);
                Assert.AreEqual(invalid, File.ReadAllText(path));
                var copy = new TrackEditor();
                Assert.IsTrue(new TrackStore(path, Encode, Decode).Load(copy));
                CollectionAssert.AreEqual(editor.Export().ids, copy.Export().ids);
            }
            finally { Cleanup(path); }
        }

        [Test]
        public void JsonUtilityKeepsValidCustomDesignInsteadOfDemo()
        {
            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");
            try
            {
                var store = new TrackStore(path, JsonUtility.ToJson, JsonUtility.FromJson<TrackData>);
                var demo = new TrackEditor();
                Assert.IsTrue(demo.Demo());
                Assert.IsTrue(store.Save(demo), store.Error);

                var custom = CustomValid();
                Assert.AreNotEqual(demo.Export().designId, custom.Export().designId);
                Assert.IsTrue(store.Save(custom), store.Error);

                var loaded = new TrackEditor();
                Assert.IsTrue(store.Load(loaded), store.Error);
                Assert.AreEqual(custom.Export().designId, loaded.Export().designId);
                CollectionAssert.AreEqual(custom.Export().ids, loaded.Export().ids);
                Assert.AreEqual(custom.Points[0].Position, loaded.Points[0].Position);
                Assert.IsTrue(loaded.Closed);
                Assert.IsTrue(loaded.Build().Valid);
            }
            finally { Cleanup(path); }
        }

        [Test]
        public void NewerTemporarySnapshotWinsOverReadableDemoPrimary()
        {
            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");
            try
            {
                var store = new TrackStore(path, JsonUtility.ToJson, JsonUtility.FromJson<TrackData>);
                var demo = new TrackEditor();
                Assert.IsTrue(demo.Demo());
                Assert.IsTrue(store.Save(demo), store.Error);

                var custom = CustomValid();
                Assert.Greater(custom.Revision, demo.Revision);
                File.WriteAllText(path + ".tmp", JsonUtility.ToJson(custom.Export()));

                var loaded = new TrackEditor();
                Assert.IsTrue(store.Load(loaded), store.Error);
                Assert.AreEqual(custom.Export().designId, loaded.Export().designId);
                Assert.AreEqual(custom.Points[0].Position, loaded.Points[0].Position);
                Assert.AreNotEqual(demo.Points[0].Position, loaded.Points[0].Position);
            }
            finally { Cleanup(path); }
        }

        [Test]
        public void InvalidUserTrackIsRestoredInsteadOfDemo()
        {
            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");
            try
            {
                var store = new TrackStore(path, JsonUtility.ToJson, JsonUtility.FromJson<TrackData>);
                var demo = new TrackEditor();
                Assert.IsTrue(demo.Demo());
                Assert.IsTrue(store.Save(demo), store.Error);

                var draft = new TrackEditor();
                Assert.IsTrue(draft.Add(new System.Numerics.Vector3(-24f, 4f, 16f)), draft.Error);
                Assert.IsTrue(draft.Add(new System.Numerics.Vector3(-10f, 5f, 20f)), draft.Error);
                Assert.IsFalse(draft.Closed);
                Assert.IsFalse(draft.Build().Valid);
                Assert.IsTrue(store.Save(draft), store.Error);

                var loaded = new TrackEditor();
                Assert.IsTrue(store.Load(loaded), store.Error);
                Assert.AreEqual(draft.Export().designId, loaded.Export().designId);
                Assert.AreEqual(2, loaded.Points.Count);
                Assert.IsFalse(loaded.Closed);
            }
            finally { Cleanup(path); }
        }

        [Test]
        public void MissingSaveDoesNotInventADemoTrack()
        {
            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");
            try
            {
                var store = new TrackStore(path, Encode, Decode);
                var editor = new TrackEditor();
                Assert.IsFalse(store.Load(editor));
                Assert.AreEqual("No hay un diseño guardado.", store.Error);
                Assert.AreEqual(0, editor.Points.Count);
            }
            finally { Cleanup(path); }
        }
    }
}
