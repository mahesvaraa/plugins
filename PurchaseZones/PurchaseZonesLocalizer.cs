#nullable enable
using System;
using System.Collections.Generic;
using Microsoft.Extensions.Localization;

namespace PurchaseZones
{
    public class PurchaseZonesLocalizer<T> : IStringLocalizer<T>
    {
        private readonly Func<IStringLocalizer> m_LocalizerFactory;
        private IStringLocalizer? m_Localizer;

        private IStringLocalizer Localizer => m_Localizer ??= m_LocalizerFactory();

        public PurchaseZonesLocalizer(Func<IStringLocalizer> localizerFactory)
        {
            m_LocalizerFactory = localizerFactory;
        }

        public LocalizedString this[string name] => Localizer[name];

        public LocalizedString this[string name, params object[] arguments] => Localizer[name, arguments];

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures)
        {
            return Localizer.GetAllStrings(includeParentCultures);
        }
    }
}
