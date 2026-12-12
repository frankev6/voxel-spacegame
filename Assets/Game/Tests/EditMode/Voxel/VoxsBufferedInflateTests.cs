using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Game.Data.Services;
using Game.Tests.Common.Perf;
using Game.Tests.EditMode.Data;
using Game.Voxel.Data;
using Game.Voxel.Model;
using NUnit.Framework;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs.LowLevel.Unsafe;
using Unity.PerformanceTesting;

namespace Game.Tests.EditMode.Voxel
{
    public sealed class VoxsBufferedInflateTests
    {
        [TearDown] public void Cleanup() => TestContentFactory.DestroyAll();
        static void Compare(byte[] bytes, ContentCatalog catalog, bool requireValid = false)
        {
            bool oldOk = VoxsCodec.TryDecodeLegacyInput(bytes, catalog, Allocator.TempJob, out var old, out var oldError);
            using (old)
            {
                bool newOk = VoxsCodec.TryDecode(bytes, catalog, Allocator.TempJob, out var current, out var error);
                using (current)
                {
                    Assert.AreEqual(oldOk, newOk, "acceptance differs for " + BitConverter.ToString(bytes.Take(32).ToArray()));
                    if (requireValid) Assert.IsTrue(oldOk, oldError);
                    if (!oldOk) return; // Inflater errors can differ in text; rejection must not differ.
                    Assert.AreEqual(old.CellSize, current.CellSize); Assert.AreEqual(old.AnchorInstance, current.AnchorInstance);
                    Assert.AreEqual(old.Partial, current.Partial); Assert.AreEqual(old.DriftWarningCount, current.DriftWarningCount);
                    Equal(old.Cells, current.Cells); Equal(old.Palette, current.Palette); Equal(old.Instances, current.Instances);
                    Equal(old.BrickCoords, current.BrickCoords); Equal(old.RemovedBricks, current.RemovedBricks);
                }
            }
        }
        static void Equal<T>(NativeList<T> a, NativeList<T> b) where T : unmanaged
        {
            Assert.AreEqual(a.Length, b.Length);
            var comparer = EqualityComparer<T>.Default;
            for (int i = 0; i < a.Length; i++) if (!comparer.Equals(a[i], b[i])) Assert.Fail("Decoded " + typeof(T).Name + " differs at " + i);
        }
        [Test]
        public void BufferedInput_MatchesLegacyForTruncationTrailingAndMutationCorpus()
        {
            var catalog = VoxsCodecTests.Catalog();
            using var source = new VoxsTestStructures(1);
            source.Source.Palette[1] = new PaletteEntry { Block = VoxsTestStructures.Block(catalog, "block_hull") };
            for (int i = 0; i < 64; i++) source.Source.Cells[i] = Cell.Palette(1);
            byte[] valid = VoxsCodec.Encode(source.Source, VoxsBlockNames.FromCatalog(catalog), VoxsEncodeOptions.ForAsset);
            Compare(valid, catalog);
            for (int n = 0; n < valid.Length; n++) Compare(valid.Take(n).ToArray(), catalog);
            foreach (int count in new[] { 1, 2, 7, 8191, 8192, 8193 })
            {
                var trailing = new byte[valid.Length + count]; valid.CopyTo(trailing, 0); Compare(trailing, catalog);
                Array.Fill(trailing, (byte)255, valid.Length, count); Compare(trailing, catalog);
            }
            var rng = new Unity.Mathematics.Random(0x153ab49u);
            for (int n = 0; n < 512; n++)
            {
                var mutated = (byte[])valid.Clone();
                int at = rng.NextInt(8, mutated.Length); mutated[at] ^= (byte)(1 << rng.NextInt(8));
                Compare(mutated, catalog);
            }
            // Concatenated complete streams are trailing input, not a second payload.
            Compare(valid.Concat(valid.Skip(8)).ToArray(), catalog);
        }
        // The reduced ground catalogue has no shipped space blueprints. Exercise
        // both readers on signed brick coordinates, palettes, damage and instances.
        static byte[] Reference(ContentCatalog catalog, out int solid)
        {
            using var grid = VoxsTestStructures.ReferenceShip(catalog, damaged: true);
            solid = 0;
            foreach (var cell in grid.Source.Cells) if (!cell.IsAir) solid++;
            Assert.Greater(solid, 0);
            var bytes = VoxsCodec.Encode(grid.Source, VoxsBlockNames.FromCatalog(catalog), VoxsEncodeOptions.ForAsset);
            Assert.AreEqual(1, bytes[6] & 1, "The paired readers must take the compressed input path.");
            Assert.Greater(bytes.Length - 8, 8192, "The reference must cross an inflater buffer boundary.");
            return bytes;
        }

        [Test]
        public void StructureCorpus_AllDecodedFieldsMatchLegacy()
        {
            var catalog = VoxsCodecTests.Catalog();
            Compare(Reference(catalog, out _), catalog, requireValid: true);
            for (uint seed = 1; seed <= 5; seed++)
            {
                using var grid = VoxsTestStructures.Random(catalog, seed);
                var bytes = VoxsCodec.Encode(grid.Source, VoxsBlockNames.FromCatalog(catalog), VoxsEncodeOptions.ForAsset);
                Compare(bytes, catalog, requireValid: true);
            }
        }

        [Test]
        public void LargeStructure_StorageProducesIdenticalCanonicalBytes()
        {
            var catalog = VoxsCodecTests.Catalog();
            var bytes = Reference(catalog, out int solid);
            Assert.IsTrue(VoxsCodec.TryDecode(bytes, catalog, Allocator.TempJob, out var decoded, out var error), error);
            using (decoded)
            using (var legacy = VoxelStructureCodec.FromDecodedLegacyStorage(decoded))
            using (var current = VoxelStructureCodec.FromDecoded(decoded))
            {
                Assert.AreEqual(solid, current.SolidCellCount);
                var names = VoxsBlockNames.FromCatalog(catalog);
                CollectionAssert.AreEqual(VoxelStructureCodec.Encode(legacy, names, VoxsEncodeOptions.ForSaveChunk),
                    VoxelStructureCodec.Encode(current, names, VoxsEncodeOptions.ForSaveChunk));
                Assert.AreEqual(legacy.Revision, current.Revision);
                Assert.AreEqual(legacy.Data.FreePages.Length, current.Data.FreePages.Length);
                Assert.AreEqual(legacy.Data.FreeSparsePages.Length, current.Data.FreeSparsePages.Length);
            }
        }
        [Test, Performance, Category("Performance")]
        public void LargeStructure_FullStructureDecodePaired()
        {
            using var settings = new ReferenceSettings(); PerfSettings.AssertReference();
            var catalog = VoxsCodecTests.Catalog();
            var bytes = Reference(catalog, out int solid);
            Compare(bytes, catalog, requireValid: true);
            var baseline = new double[300]; var buffered = new double[300];
            var legacyCodec = new double[300]; var bufferedCodec = new double[300];
            var legacyStorage = new double[300]; var bufferedStorage = new double[300];
            int brickCount = 0, instanceCount = 0, denseCells = 0;
            for (int i = -60; i < 300; i++)
            {
                (double total, double codec, double storage) a, b;
                if ((i & 1) == 0) { a = Measure(true); b = Measure(false); }
                else { b = Measure(false); a = Measure(true); }
                if (i >= 0)
                {
                    baseline[i] = a.total; buffered[i] = b.total;
                    legacyCodec[i] = a.codec; bufferedCodec[i] = b.codec;
                    legacyStorage[i] = a.storage; bufferedStorage[i] = b.storage;
                }
            }
            TestContext.WriteLine($"Synthetic reference: {bytes.Length} compressed bytes, {solid} solid cells, {brickCount} bricks, {instanceCount} instances, {denseCells} dense cells; full decode+structure storage (legacy one-byte+managed storage versus buffered+Burst storage), disposal excluded; 60 warmup/300 paired samples");
            new PerfRun(TestContext.CurrentContext.Test.FullName).AddSamples("LegacyDecodeMs", baseline)
                .AddSamples("BufferedDecodeMs", buffered)
                .AddSamples("LegacyCodecMs", legacyCodec).AddSamples("BufferedCodecMs", bufferedCodec)
                .AddSamples("LegacyStorageMs", legacyStorage).AddSamples("BufferedStorageMs", bufferedStorage).Write();
            (double total, double codec, double storage) Measure(bool legacy)
            {
                var timer = Stopwatch.StartNew();
                VoxsDecoded decoded; string error;
                bool ok = legacy ? VoxsCodec.TryDecodeLegacyInput(bytes, catalog, Allocator.TempJob, out decoded, out error)
                    : VoxsCodec.TryDecode(bytes, catalog, Allocator.TempJob, out decoded, out error);
                double codecMs = timer.Elapsed.TotalMilliseconds;
                using (decoded)
                {
                    Assert.IsTrue(ok, error);
                    double storageStart = timer.Elapsed.TotalMilliseconds;
                    using var structure = legacy ? VoxelStructureCodec.FromDecodedLegacyStorage(decoded) : VoxelStructureCodec.FromDecoded(decoded); timer.Stop();
                    brickCount = decoded.BrickCoords.Length; instanceCount = decoded.Instances.Length; denseCells = decoded.Cells.Length;
                    Assert.AreEqual(solid, structure.SolidCellCount);
                    return (timer.Elapsed.TotalMilliseconds, codecMs, timer.Elapsed.TotalMilliseconds - storageStart);
                }
            }
        }
        sealed class ReferenceSettings : IDisposable
        {
            readonly bool burst = BurstCompiler.Options.EnableBurstCompilation, safety = BurstCompiler.Options.EnableBurstSafetyChecks,
                synchronous = BurstCompiler.Options.EnableBurstCompileSynchronously, debugger = JobsUtility.JobDebuggerEnabled;
            readonly NativeLeakDetectionMode leaks = NativeLeakDetection.Mode;
            internal ReferenceSettings()
            {
                BurstCompiler.Options.EnableBurstCompilation = true; BurstCompiler.Options.EnableBurstSafetyChecks = false;
                BurstCompiler.Options.EnableBurstCompileSynchronously = true; JobsUtility.JobDebuggerEnabled = false;
                NativeLeakDetection.Mode = NativeLeakDetectionMode.Disabled;
            }
            public void Dispose()
            {
                BurstCompiler.Options.EnableBurstCompilation = burst; BurstCompiler.Options.EnableBurstSafetyChecks = safety;
                BurstCompiler.Options.EnableBurstCompileSynchronously = synchronous; JobsUtility.JobDebuggerEnabled = debugger;
                NativeLeakDetection.Mode = leaks;
            }
        }
    }
}
