#nullable enable
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using OpenMod.API.Plugins;
using UEssentialsOpenMod.Configuration;

using Microsoft.Extensions.DependencyInjection;
using OpenMod.API.Ioc;

namespace UEssentialsOpenMod.Services
{
    [PluginServiceImplementation(Lifetime = ServiceLifetime.Singleton)]
    public class WebResourceManager : IWebResourceManager
    {
        private readonly ILogger<WebResourceManager> m_Logger;
        private readonly IConfiguration m_Configuration;
        private readonly HttpClient m_HttpClient;

        public ConcurrentDictionary<string, string> LoadedResources { get; } = new ConcurrentDictionary<string, string>();

        IReadOnlyDictionary<string, string> IWebResourceManager.LoadedResources => LoadedResources;

        public WebResourceManager(ILogger<WebResourceManager> logger, IConfiguration configuration)
        {
            m_Logger = logger;
            m_Configuration = configuration;
            m_HttpClient = new HttpClient();
        }

        public async Task LoadWebResourcesAsync()
        {
            var config = m_Configuration.Get<UEssentialsConfiguration>();
            if (config == null) return;

            var webResourcesConfig = config.WebResources;

            if (!webResourcesConfig.Enabled)
            {
                m_Logger.LogInformation("WebResources are disabled in configuration.");
                return;
            }

            foreach (var urlEntry in webResourcesConfig.URLs)
            {
                var name = urlEntry.Key;
                var url = urlEntry.Value;

                try
                {
                    m_Logger.LogInformation($"WebResources: Loading '{name}' from '{url}'...");
                    var fileContents = await m_HttpClient.GetStringAsync(url);

                    if (string.IsNullOrEmpty(fileContents))
                    {
                        m_Logger.LogWarning($"WebResources: The file contents of '{name}' from '{url}' is null or empty. Skipping...");
                        continue;
                    }

                    LoadedResources[name] = fileContents;
                    m_Logger.LogInformation($"WebResources: Successfully loaded '{name}' from '{url}'.");
                }
                catch (HttpRequestException ex)
                {
                    m_Logger.LogError(ex, $"WebResources: Failed to download '{name}' from '{url}'. HTTP request failed.");
                }
                catch (Exception ex)
                {
                    m_Logger.LogError(ex, $"WebResources: An unexpected error occurred while loading '{name}' from '{url}'.");
                }
            }
        }
    }
}