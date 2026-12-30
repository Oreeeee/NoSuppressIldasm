using HarmonyLib;
using Microsoft.VisualStudio;
using Microsoft.VisualStudio.Shell;
using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace NoSuppressIldasm
{
    /// <summary>
    /// This is the class that implements the package exposed by this assembly.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The minimum requirement for a class to be considered a valid package for Visual Studio
    /// is to implement the IVsPackage interface and register itself with the shell.
    /// This package uses the helper classes defined inside the Managed Package Framework (MPF)
    /// to do it: it derives from the Package class that provides the implementation of the
    /// IVsPackage interface and uses the registration attributes defined in the framework to
    /// register itself and its components with the shell. These attributes tell the pkgdef creation
    /// utility what data to put into .pkgdef file.
    /// </para>
    /// <para>
    /// To get loaded into VS, the package must be referred by &lt;Asset Type="Microsoft.VisualStudio.VsPackage" ...&gt; in .vsixmanifest file.
    /// </para>
    /// </remarks>
    [PackageRegistration(UseManagedResourcesOnly = true, AllowsBackgroundLoading = true)]
    [Guid(NoSuppressIldasmPackage.PackageGuidString)]
    [ProvideAutoLoad(VSConstants.UICONTEXT.ShellInitialized_string, PackageAutoLoadFlags.BackgroundLoad)]
    public sealed class NoSuppressIldasmPackage : AsyncPackage
    {
        /// <summary>
        /// NoSuppressIldasmPackage GUID string.
        /// </summary>
        public const string PackageGuidString = "8a0e8935-dbb1-4465-88a5-9eaaf9038af6";
        private static bool Initialized = false;

        #region Package Members

        /// <summary>
        /// Initialization of the package; this method is called right after the package is sited, so this is the place
        /// where you can put all the initialization code that rely on services provided by VisualStudio.
        /// </summary>
        /// <param name="cancellationToken">A cancellation token to monitor for initialization cancellation, which can occur when VS is shutting down.</param>
        /// <param name="progress">A provider for progress updates.</param>
        /// <returns>A task representing the async work of package initialization, or an already completed task if there is none. Do not return null from this method.</returns>
        protected override async Task InitializeAsync(CancellationToken cancellationToken, IProgress<ServiceProgressData> progress)
        {
            if (Initialized) return;

            // Maybe the assembly is loaded already?
            Assembly? debugEngine = null;
            foreach (Assembly ass in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (ass.GetName().Name == "vsdebugeng.manimpl")
                    debugEngine = ass;
            }

            if (debugEngine != null)
            {
                InitializeHook(debugEngine);
                goto finalize;
            }

            // It's not loaded so initialize when it is loaded
            AppDomain.CurrentDomain.AssemblyLoad += OnAssemblyLoadHandler;

            finalize:
            // When initialized asynchronously, the current thread may be a background thread at this point.
            // Do any initialization that requires the UI thread after switching to the UI thread.
            await this.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
        }

        private static void OnAssemblyLoadHandler(object sender, AssemblyLoadEventArgs args)
        {
            Assembly ass = args.LoadedAssembly;
            if (ass.GetName().Name != "vsdebugeng.manimpl") return;

            InitializeHook(ass);

            AppDomain.CurrentDomain.AssemblyLoad -= OnAssemblyLoadHandler;
        }

        private static void InitializeHook(Assembly debugEngine)
        {
            if (Initialized) return;

            MethodInfo? targetMethod = debugEngine.GetType("VSDebugEngine.ClrDecompiler.EntryPoint").GetMethod("ModuleHasAssemblyAttribute", BindingFlags.Static | BindingFlags.NonPublic);
            if (targetMethod == null)
                return;

            Harmony harmony = new Harmony("oreeeee.nosuppressildasm");
            harmony.Patch(targetMethod, prefix: new HarmonyMethod(AccessTools.Method(typeof(NoSuppressIldasmPackage), nameof(PatchMethod))));

            Initialized = true;
        }

        private static bool PatchMethod(ref string __1, ref bool __result)
        {
            if (__1 == "System.Runtime.CompilerServices.SuppressIldasmAttribute")
            {
                // Return false as the result and don't continue the control flow
                __result = false;
                return false;
            }

            // Return the control flow to the function
            return true;
        }

        #endregion
    }
}
