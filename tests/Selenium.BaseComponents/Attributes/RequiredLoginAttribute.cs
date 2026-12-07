using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;

namespace Selenium.BaseComponents.Attributes
{
    [AttributeUsage(
        AttributeTargets.Method,
        AllowMultiple = true,
        Inherited = true)]
    public sealed class RequiredLoginAttribute
        : Attribute, IApplyToTest
    {
        public string Alias { get; }

        public RequiredLoginAttribute(string alias)
        {
            if (string.IsNullOrWhiteSpace(alias))
            {
                throw new ArgumentException(
                    "Login alias cannot be empty.",
                    nameof(alias));
            }

            Alias = alias.Trim();
        }

        public void ApplyToTest(Test test)
        {
            test.Properties.Add("RequiredLogin", Alias);
        }
    }
}