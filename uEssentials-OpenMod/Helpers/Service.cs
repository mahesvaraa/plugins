#nullable enable
using System;
using Microsoft.Extensions.DependencyInjection;
using OpenMod.API.Permissions;

namespace UEssentialsOpenMod.Helpers
{
    public static class Service
    {
        private static IServiceProvider? s_ServiceProvider;

        public static void Initialize(IServiceProvider serviceProvider)
        {
            s_ServiceProvider = serviceProvider;
        }

        public static void Deinitialize()
        {
            s_ServiceProvider = null;
        }

        public static T? GetService<T>() where T : class
        {
            try
            {
                return s_ServiceProvider?.GetService<T>();
            }
            catch (ObjectDisposedException)
            {
                return null;
            }
        }

        public static T GetRequiredService<T>() where T : class
        {
            if (s_ServiceProvider == null)
                throw new InvalidOperationException("Service helper not initialized");
            return s_ServiceProvider.GetRequiredService<T>();
        }

        public static IPermissionChecker PermissionChecker => GetRequiredService<IPermissionChecker>();
    }
}
