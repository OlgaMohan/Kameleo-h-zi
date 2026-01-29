using System;
using System.Threading.Tasks;
using Kameleo.LocalApiClient;
using Kameleo.LocalApiClient.Model;
using Microsoft.Playwright;

class Program
{
    static async Task Main(string[] args)
    {
        Console.WriteLine("Kameleo + Playwright teszt indul");

        // 1. Kapcsolódás a futó Kameleo Local API-hoz
        var client = new KameleoLocalApiClient(new Uri("http://localhost:5050"));

        // 2. Chrome fingerprint keresése 
        var fingerprints = await client.Fingerprint.SearchFingerprintsAsync(
            deviceType: "desktop",
            browserProduct: "chrome"
        );

        if (fingerprints.Count == 0)
        {
            Console.WriteLine("Nem található Chrome fingerprint");
            return;
        }

        // 3. Profil létrehozása
        var profile = await client.Profile.CreateProfileAsync(
            new CreateProfileRequest(fingerprints[0].Id)
            {
                Name = "playwright-screenshot-demo"
            }
        );

        Console.WriteLine($"Profil létrehozva: {profile.Id}");

        // 4. Profil indítása
        await client.Profile.StartProfileAsync(profile.Id);

        // 5. Playwright inicializálása
        using var playwright = await Playwright.CreateAsync();

        // 6. Csatlakozás a Kameleo Chrome-hoz CDP-n keresztül
        var wsEndpoint = $"ws://localhost:5050/playwright/{profile.Id}";
        var browser = await playwright.Chromium.ConnectOverCDPAsync(wsEndpoint);

        var context = browser.Contexts[0];
        var page = await context.NewPageAsync();

        // 7. Oldal megnyitása
        await page.GotoAsync("https://demo.fingerprint.com/playground");

        // 8. Várakozás, amíg a fingerprint ténylegesen lefut
        await page.WaitForSelectorAsync(
            "text=Your Visitor ID",
            new PageWaitForSelectorOptions
            {
                Timeout = 30000
            }
        );

        // 9. Várakozás a stabil renderhez
        await page.WaitForTimeoutAsync(2000);

        // 10. Screenshot készítése
        await page.ScreenshotAsync(new PageScreenshotOptions
        {
            Path = "fingerprint.png",
            FullPage = true
        });

        Console.WriteLine("Screenshot elkészült: fingerprint.png");

        // 11. Profil leállítása
        await client.Profile.StopProfileAsync(profile.Id);

        Console.WriteLine("Program vége");
    }
}
