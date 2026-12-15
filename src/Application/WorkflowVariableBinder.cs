using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Automation.Application
{
    public sealed class WorkflowVariableBinder
    {
        private static readonly Regex Placeholder = new Regex(@"\$\{([^{}]+)\}", RegexOptions.CultureInvariant);

        public string Bind(string template, IReadOnlyDictionary<string, string> variables)
        {
            if (template == null) return null;
            return Placeholder.Replace(template, delegate(Match match)
            {
                string value;
                if (variables == null || !variables.TryGetValue(match.Groups[1].Value, out value))
                    throw new InvalidOperationException("Workflow variable is missing.");
                return value ?? String.Empty;
            });
        }
    }
}
