using System.Collections.Concurrent;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Bogus;

namespace Amag.Symmetry.Api.DemoMode;

/// <summary>
/// Singleton so the real-value -> fake-value mapping is shared and consistent across every
/// request for the life of the API process, and rebuilt fresh (nothing persisted) on restart.
///
/// PII is matched by exact (case-insensitive) JSON property name, not by CLR type, since the
/// same field names recur across many different AMAG-generated response types (e.g.
/// FirstName/LastName appear on XML_CardHolder, nested inside a "who" object on
/// XML_Alarm/XML_Activity, and again on XML_ImportDataCardHolderStatus). Matching is exact
/// equality, not substring - CompanyID and CompanyDescription are separate fields on the same
/// objects, and a substring match on "company" would incorrectly also touch the harmless
/// CompanyID int. See docs/live-verification-checklist.md's demo-mode entry for the full field
/// inventory this was built against.
///
/// Fake names/companies/addresses come from Bogus (bundled data, no network calls) rather than a
/// small hand-written pool, at the user's explicit request for more variety than a handful of
/// hardcoded names would give across a real demo dataset.
/// </summary>
public sealed class DemoModeAnonymizer : IDemoModeAnonymizer
{
    private static readonly Regex EmbeddedCardNumberPattern = new(@"\[(\d+)\]", RegexOptions.Compiled);

    private static readonly string[] DoorSuffixes =
    [
        "Main Entry", "Lobby Door", "Rear Door", "Gate 1", "Loading Dock",
        "Stairwell Door", "Garage Entry", "Side Door", "Emergency Exit", "Elevator Lobby",
    ];

    // Bogus's Faker/Randomizer isn't documented as thread-safe for concurrent calls, and this API
    // handles concurrent requests - every generator call below goes through _fakerLock.
    private readonly Faker _faker = new();
    private readonly object _fakerLock = new();

    private readonly ConcurrentDictionary<string, string> _firstNames = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, string> _lastNames = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, string> _ackUserNames = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, string> _usernames = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, string> _employeeRefs = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, string> _cardIdentifiers = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, string> _cardNumbers = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, string> _companies = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, string> _locations = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, string> _personalData = new(StringComparer.Ordinal);

    // Fake -> real, for the three field types AMAG's cardholder search can actually be queried by
    // (see DemoSearchFieldType) - lets a follow-up search use a fake value this process handed out
    // in an earlier response (e.g. "look up card number 384021" where 384021 is itself a fake
    // number from a prior activity query) and transparently resolve to the real record. Populated
    // in lockstep with the forward maps above, never written to independently.
    private readonly ConcurrentDictionary<string, string> _lastNamesReverse = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, string> _cardNumbersReverse = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, string> _employeeRefsReverse = new(StringComparer.Ordinal);

    // Fake card numbers/identifiers are freely generated (not drawn from a small fixed pool), so
    // unlike names/companies they need explicit collision protection on the fake side - two
    // different real card numbers coincidentally landing on the same fake number would look like
    // a real bug in a demo (two people sharing one card), not a harmless coincidence.
    private readonly HashSet<string> _usedCardNumbers = [];
    private readonly object _cardNumberLock = new();
    private int _nextPersonalDataId;

    public void Scrub(JsonNode? root) => ScrubNode(root);

    public string UnscrubSearchValue(DemoSearchFieldType fieldType, string value)
    {
        var reverse = fieldType switch
        {
            DemoSearchFieldType.LastName => _lastNamesReverse,
            DemoSearchFieldType.CardNumber => _cardNumbersReverse,
            DemoSearchFieldType.EmployeeReference => _employeeRefsReverse,
            _ => throw new ArgumentOutOfRangeException(nameof(fieldType), fieldType, null),
        };

        return reverse.TryGetValue(value, out var real) ? real : value;
    }

    private void ScrubNode(JsonNode? node)
    {
        switch (node)
        {
            case JsonObject obj:
                foreach (var key in obj.Select(kv => kv.Key).ToList())
                {
                    ScrubProperty(obj, key);
                }

                break;
            case JsonArray arr:
                foreach (var item in arr)
                {
                    ScrubNode(item);
                }

                break;
        }
    }

    private void ScrubProperty(JsonObject obj, string key)
    {
        var value = obj[key];
        if (value is not JsonValue jv)
        {
            // Not a scalar - recurse into the nested object/array (or no-op for a JSON null).
            ScrubNode(value);
            return;
        }

        switch (key.ToLowerInvariant())
        {
            case "firstname":
                if (TryGetNonEmptyString(jv, out var firstName))
                {
                    obj[key] = _firstNames.GetOrAdd(firstName, _ => GenerateFirstName());
                }

                return;
            case "lastname":
                if (TryGetNonEmptyString(jv, out var lastName))
                {
                    obj[key] = _lastNames.GetOrAdd(lastName, _ =>
                    {
                        var fake = GenerateLastName();
                        _lastNamesReverse[fake] = lastName;
                        return fake;
                    });
                }

                return;
            case "ackusername":
                if (TryGetNonEmptyString(jv, out var ackUser))
                {
                    obj[key] = _ackUserNames.GetOrAdd(ackUser, _ => GenerateFullName());
                }

                return;
            case "username":
                if (TryGetNonEmptyString(jv, out var username))
                {
                    obj[key] = _usernames.GetOrAdd(username, _ => GenerateUsername());
                }

                return;
            case "employeereference":
            case "employeenumber":
                if (TryGetNonEmptyString(jv, out var employeeRef))
                {
                    obj[key] = _employeeRefs.GetOrAdd(employeeRef, _ =>
                    {
                        var fake = $"EMP-{Random.Shared.Next(1000, 9999)}";
                        _employeeRefsReverse[fake] = employeeRef;
                        return fake;
                    });
                }

                return;
            case "cardidentifier":
                if (TryGetNonEmptyString(jv, out var cardIdentifier))
                {
                    obj[key] = _cardIdentifiers.GetOrAdd(cardIdentifier, _ => $"ID{Random.Shared.Next(100000, 999999)}");
                }

                return;
            case "cardnumber":
                if (jv.TryGetValue<int>(out var cardNumberInt) && cardNumberInt > 0)
                {
                    obj[key] = int.Parse(GetOrCreateFakeCardNumber(cardNumberInt.ToString()));
                }

                return;
            case "cardnumberstring":
                if (TryGetNonEmptyString(jv, out var cardNumberString) && cardNumberString.All(char.IsDigit))
                {
                    obj[key] = GetOrCreateFakeCardNumber(cardNumberString);
                }

                return;
            case "what":
            case "txnconditionname":
                if (TryGetNonEmptyString(jv, out var conditionText))
                {
                    obj[key] = EmbeddedCardNumberPattern.Replace(conditionText, m => $"[{GetOrCreateFakeCardNumber(m.Groups[1].Value)}]");
                }

                return;
            case "company":
            case "companydescription":
                if (TryGetNonEmptyString(jv, out var company))
                {
                    obj[key] = _companies.GetOrAdd(company, _ => GenerateCompanyName());
                }

                return;
            case "where":
            case "location":
            case "devicedescription":
            case "readerdescription":
            case "readergroupdescription":
            case "accessgroupdescription":
                if (TryGetNonEmptyString(jv, out var location))
                {
                    obj[key] = _locations.GetOrAdd(location, _ => GenerateLocationName());
                }

                return;
            case "data":
                // Free-form personal-data value (Building/Tenant/Suite/etc. - can't tell which
                // without a separate title lookup this scrubber doesn't have access to), so a
                // deterministic placeholder is more honest than a "realistic"-looking fake.
                if (TryGetNonEmptyString(jv, out var personalData))
                {
                    obj[key] = _personalData.GetOrAdd(personalData, _ => $"REDACTED-{Interlocked.Increment(ref _nextPersonalDataId)}");
                }

                return;
            case "faceimage":
            case "signatureimage":
                obj[key] = null;
                return;
        }
    }

    private string GetOrCreateFakeCardNumber(string realDigits)
    {
        return _cardNumbers.GetOrAdd(realDigits, _ =>
        {
            lock (_cardNumberLock)
            {
                string candidate;
                do
                {
                    candidate = GenerateRandomDigits(realDigits.Length);
                }
                while (!_usedCardNumbers.Add(candidate));

                _cardNumbersReverse[candidate] = realDigits;
                return candidate;
            }
        });
    }

    private static string GenerateRandomDigits(int length)
    {
        if (length <= 0)
        {
            length = 8;
        }

        var chars = new char[length];
        chars[0] = (char)('1' + Random.Shared.Next(9)); // avoid a leading zero changing the digit count
        for (var i = 1; i < length; i++)
        {
            chars[i] = (char)('0' + Random.Shared.Next(10));
        }

        return new string(chars);
    }

    private string GenerateFirstName()
    {
        lock (_fakerLock)
        {
            return _faker.Name.FirstName();
        }
    }

    private string GenerateLastName()
    {
        lock (_fakerLock)
        {
            return _faker.Name.LastName();
        }
    }

    private string GenerateFullName()
    {
        lock (_fakerLock)
        {
            return _faker.Name.FullName();
        }
    }

    private string GenerateUsername()
    {
        lock (_fakerLock)
        {
            return _faker.Internet.UserName();
        }
    }

    private string GenerateCompanyName()
    {
        lock (_fakerLock)
        {
            return _faker.Company.CompanyName();
        }
    }

    private string GenerateLocationName()
    {
        string address;
        lock (_fakerLock)
        {
            address = _faker.Address.StreetAddress();
        }

        return $"{address} - {DoorSuffixes[Random.Shared.Next(DoorSuffixes.Length)]}";
    }

    private static bool TryGetNonEmptyString(JsonValue jv, out string value)
    {
        if (jv.TryGetValue<string>(out var s) && !string.IsNullOrEmpty(s))
        {
            value = s;
            return true;
        }

        value = string.Empty;
        return false;
    }
}
