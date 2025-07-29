using System.Text.RegularExpressions;

namespace Domain.ValueObject
{
    public class Url
    {
        public string Value { get; }

        public Url(string value)
        {
            if (string.IsNullOrWhiteSpace(value) || !IsValidUrl(value))
                throw new ArgumentException("Invalid URL format.");
            Value = value;
        }

        private bool IsValidUrl(string url)
        {
            return Regex.IsMatch(url, @"^(https?://)?([a-z0-9-]+\.)+[a-z]{2,}(/.*)?$", RegexOptions.IgnoreCase);
        }

        public override bool Equals(object obj) => obj is Url url && Value == url.Value;
        public override int GetHashCode() => Value.GetHashCode();

        public static implicit operator string(Url url) => url.Value; 
    }
}