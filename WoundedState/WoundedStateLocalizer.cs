using System;
using System.Collections.Generic;
using Microsoft.Extensions.Localization;

namespace WoundedState
{
    public class WoundedStateLocalizer<T> : IStringLocalizer<T>
    {
        private readonly Func<IStringLocalizer> _localizerFactory;
        private IStringLocalizer _localizer;

        private IStringLocalizer Localizer => _localizer ??= _localizerFactory();

        public WoundedStateLocalizer(Func<IStringLocalizer> localizerFactory)
        {
            _localizerFactory = localizerFactory;
        }

        public LocalizedString this[string name] => Localizer[name];

        public LocalizedString this[string name, params object[] arguments] => Localizer[name, arguments];

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures)
        {
            return Localizer.GetAllStrings(includeParentCultures);
        }
    }
}
