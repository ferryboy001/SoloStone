using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace SoloStone
{
    // An isolated client can submit speech and cancellation to Tolk in the desktop session.
    // The channel accepts only these two operations. It is scoped to the lifetime of one game process.
    internal sealed class ContainerSpeech : IDisposable
    {
        const int MaxTextBytes = 65536;
        const long MaxQueueBytes = 32 * 1024 * 1024;
        readonly string installRoot, queuePath, readerPath, library;
        readonly FileStream queue;
        volatile bool stopping;
        readonly Thread thread;

        ContainerSpeech(string reports, string run, string library)
        {
            this.library = library;
            installRoot = Path.GetDirectoryName(reports);
            var endpoint = Path.Combine(reports, "maccess-speech-" + run);
            queuePath = endpoint + ".queue";
            readerPath = endpoint + ".reader";
            queue = new FileStream(queuePath, FileMode.CreateNew, FileAccess.ReadWrite,
                FileShare.ReadWrite | FileShare.Delete, 4096, FileOptions.DeleteOnClose);
            thread = new Thread(Run) { IsBackground = true, Name = "Maccess screen reader" };
            thread.SetApartmentState(ApartmentState.MTA);
            thread.Start();
        }

        internal static ContainerSpeech Start(string reports, string run, string client)
        {
            try
            {
                var library = Safety.Child(client, "Accessibility/HearthstoneAccess/Tolk.dll");
                return File.Exists(library) ? new ContainerSpeech(reports, run, library) : null;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is InvalidOperationException)
            {
                return null;
            }
        }

        void Run()
        {
            IntPtr module = IntPtr.Zero;
            Lifecycle unload = null;
            try
            {
                module = LoadLibraryEx(library, IntPtr.Zero, 8); // LOAD_WITH_ALTERED_SEARCH_PATH
                if (module == IntPtr.Zero) return;
                var load = Export<Lifecycle>(module, "Tolk_Load");
                unload = Export<Lifecycle>(module, "Tolk_Unload");
                var trySapi = Export<SetFlag>(module, "Tolk_TrySAPI");
                var preferSapi = Export<SetFlag>(module, "Tolk_PreferSAPI");
                var detect = Export<Detect>(module, "Tolk_DetectScreenReader");
                var silence = Export<Silence>(module, "Tolk_Silence");
                var output = Export<Output>(module, "Tolk_Output");
                trySapi(true);
                preferSapi(false);
                load();

                var watch = Stopwatch.StartNew();
                long nextScan = 0;
                string active = null;
                string acceptedReader = null;
                using (var reader = new BinaryReader(queue, Encoding.UTF8, leaveOpen: true))
                {
                    while (!stopping)
                    {
                        if (watch.ElapsedMilliseconds >= nextScan)
                        {
                            nextScan = watch.ElapsedMilliseconds + 1000;
                            preferSapi(true);
                            preferSapi(false);
                            var detected = ReaderName(detect);
                            if (active != detected || !File.Exists(readerPath))
                            {
                                active = detected;
                                PublishReader(active);
                            }
                        }

                        if (queue.Length > MaxQueueBytes) break;
                        long start = queue.Position;
                        if (queue.Length - start < sizeof(int) + sizeof(byte))
                        {
                            Thread.Sleep(15);
                            continue;
                        }
                        int length = reader.ReadInt32();
                        byte operation = reader.ReadByte();
                        if (length < 0 || length > MaxTextBytes || operation > 2 || (operation == 0) != (length == 0))
                            break;
                        if (queue.Length - queue.Position < length)
                        {
                            queue.Position = start;
                            Thread.Sleep(15);
                            continue;
                        }
                        var text = reader.ReadBytes(length);
                        var selected = ReaderName(detect);
                        if (selected == null) continue;
                        if (operation == 0) silence();
                        else if (output(Encoding.UTF8.GetString(text), operation == 2) && selected != acceptedReader)
                        {
                            acceptedReader = selected;
                            InstallerLog.Write(installRoot, "Maccess desktop speech accepted by " + selected + ".");
                        }
                    }
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException ||
                e is EntryPointNotFoundException || e is InvalidOperationException)
            {
                // The client will fall back when the reader status disappears.
            }
            finally
            {
                if (unload != null) unload();
                if (module != IntPtr.Zero) FreeLibrary(module);
                queue.Dispose();
                Delete(readerPath);
            }
        }

        void PublishReader(string reader)
        {
            // Atomically publish a complete status, including the empty status when no reader is running.
            var temp = readerPath + ".tmp";
            try
            {
                using (var status = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    var bytes = Encoding.UTF8.GetBytes(reader ?? "");
                    status.Write(bytes, 0, bytes.Length);
                }
                if (!MoveFileEx(temp, readerPath, 1))
                    throw new IOException("Could not publish the active screen reader.");
            }
            finally { Delete(temp); }
        }

        static string ReaderName(Detect detect)
        {
            var reader = Marshal.PtrToStringUni(detect());
            return reader == "SAPI" || reader == "OneCore" ? null : reader;
        }

        static void Delete(string path)
        {
            try { File.Delete(path); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        static T Export<T>(IntPtr module, string name) where T : Delegate
        {
            var address = GetProcAddress(module, name);
            if (address == IntPtr.Zero) throw new EntryPointNotFoundException(name);
            return Marshal.GetDelegateForFunctionPointer<T>(address);
        }

        public void Dispose()
        {
            stopping = true;
            thread.Join(500);
        }

        [UnmanagedFunctionPointer(CallingConvention.Winapi)] delegate void Lifecycle();
        [UnmanagedFunctionPointer(CallingConvention.Winapi)] delegate void SetFlag([MarshalAs(UnmanagedType.I1)] bool value);
        [UnmanagedFunctionPointer(CallingConvention.Winapi)] delegate IntPtr Detect();
        [UnmanagedFunctionPointer(CallingConvention.Winapi)]
        [return: MarshalAs(UnmanagedType.I1)] delegate bool Silence();
        [UnmanagedFunctionPointer(CallingConvention.Winapi, CharSet = CharSet.Unicode)]
        [return: MarshalAs(UnmanagedType.I1)] delegate bool Output(string text, [MarshalAs(UnmanagedType.I1)] bool interrupt);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, EntryPoint = "LoadLibraryExW")] static extern IntPtr LoadLibraryEx(string path, IntPtr file, uint flags);
        [DllImport("kernel32.dll", ExactSpelling = true)] static extern IntPtr GetProcAddress(IntPtr module, string name);
        [DllImport("kernel32.dll")] static extern bool FreeLibrary(IntPtr module);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, EntryPoint = "MoveFileExW")] static extern bool MoveFileEx(string from, string to, uint flags);
    }
}
