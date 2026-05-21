using System;
using System.IO;
using System.Reflection;
using ProjectChorus;
using WorldMachineLoader.API.Core;
using WorldMachineLoader.API.Interfaces;

namespace ProjectChorus
{
    public class ProjectChorusMod : IMod
    {
        private static bool _resolveHookInstalled;
        private ProjectChorusCore _coreMod;

        public void OnLoad(ModContext modContext)
        {
            InstallAssemblyResolver();
            _coreMod = new ProjectChorusCore();
            _coreMod.OnLoad(modContext);
        }

        private static void InstallAssemblyResolver()
        {
            if (_resolveHookInstalled) return;
            _resolveHookInstalled = true;
            AppDomain.CurrentDomain.AssemblyResolve += ResolveAssembly;
        }

        private static Assembly ResolveAssembly(object sender, ResolveEventArgs args)
        {
            var name = new AssemblyName(args.Name).Name;
            var dir = Path.GetDirectoryName(typeof(ProjectChorusMod).Assembly.Location);
            while (dir != null)
            {
                var path = Path.Combine(dir, name + ".dll");
                if (File.Exists(path))
                    return Assembly.LoadFrom(path);
                var exePath = Path.Combine(dir, name + ".exe");
                if (File.Exists(exePath))
                    return Assembly.LoadFrom(exePath);
                var parent = Path.GetDirectoryName(dir);
                if (parent == dir) break;
                dir = parent;
            }
            return null;
        }

        public void OnShutdown()
        {
            _coreMod?.OnShutdown();
        }
    }
}