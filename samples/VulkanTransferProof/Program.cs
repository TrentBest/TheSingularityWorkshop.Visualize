using TheSingularityWorkshop.Visualize.GPU;
using TheSingularityWorkshop.Visualize.GPU.Vulkan;

var provider = new VulkanAdapterProvider();
var adapters = await provider.EnumerateAdaptersAsync();
var software = adapters.FirstOrDefault(adapter => adapter.Type == GpuAdapterType.Software)
    ?? throw new InvalidOperationException(
        $"The software Vulkan ICD was not enumerated. Adapters: {string.Join(", ", adapters.Select(adapter => $"{adapter.Name} ({adapter.Type})"))}");

Console.WriteLine($"SOFTWARE_VULKAN_ADAPTER={software.Name}");
Console.WriteLine($"ADAPTER_ID={software.AdapterId}");

await using var device = await VulkanGpuDevice.CreateAsync(software.AdapterId);
if (!device.Info.IsSoftware)
    throw new InvalidOperationException("The selected Vulkan adapter was not classified as software.");

await using var buffer = await device.CreateBufferAsync(new GpuBufferDescriptor(
    4096,
    GpuBufferUsage.TransferDestination | GpuBufferUsage.TransferSource,
    "Lavapipe transfer round-trip proof"));

var first = Enumerable.Range(0, 1024).Select(index => (byte)((index * 37 + 11) & 0xff)).ToArray();
var second = Enumerable.Range(0, 1536).Select(index => (byte)((index * 19 + 73) & 0xff)).ToArray();
var third = Enumerable.Range(0, 512).Select(index => (byte)((index * 13 + 191) & 0xff)).ToArray();

await device.UploadAsync(buffer, first, 0);
await device.UploadAsync(buffer, second, 1024);
await device.UploadAsync(buffer, third, 3072);

var firstReadback = await device.ReadbackAsync(buffer, (ulong)first.Length, 0);
var secondReadback = await device.ReadbackAsync(buffer, (ulong)second.Length, 1024);
var thirdReadback = await device.ReadbackAsync(buffer, (ulong)third.Length, 3072);

AssertEqual(first, firstReadback, "first upload/readback");
AssertEqual(second, secondReadback, "second upload/readback");
AssertEqual(third, thirdReadback, "third upload/readback");

var full = await device.ReadbackAsync(buffer, 4096);
AssertEqual(first, full.AsSpan(0, first.Length).ToArray(), "full-buffer first range");
AssertEqual(second, full.AsSpan(1024, second.Length).ToArray(), "full-buffer second range");
AssertEqual(third, full.AsSpan(3072, third.Length).ToArray(), "full-buffer third range");

Console.WriteLine("PASS: software Vulkan device creation, native allocation, three fenced uploads, bounded readbacks, and byte-for-byte verification.");
Console.WriteLine("EVIDENCE_CLASS=SOFTWARE_VULKAN_ONLY");
Console.WriteLine("NOT_PROVEN=physical GPU performance, rendering, pixels, host presentation");

static void AssertEqual(byte[] expected, byte[] actual, string operation)
{
    if (!expected.AsSpan().SequenceEqual(actual))
        throw new InvalidOperationException($"Byte mismatch during {operation}.");
}
