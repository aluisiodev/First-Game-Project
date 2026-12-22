using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AIBox
{
    /// <summary>
    /// Kez(i)avana navigation (as in aluOS): typeable address bar, back, Alulugle (home and search),
    /// Clima da Selva de Pedra (climaselva.com, 7 days) and the 404 page. The older sites (Portal Agora, desligados.net,
    /// PigeonMail, text pages) are still in WorkNotebook.Apps.cs/WorkNotebook.cs; here they are found by address.
    /// </summary>
    public partial class WorkNotebook
    {
        const string HomeAddress = "alulugle.com", WeatherAddress = "climaselva.com";

        InputField addressField;
        Button siteBackButton;
        readonly List<string> siteHistory = new List<string>();
        string currentAddress;
        readonly List<GameObject> browserPages = new List<GameObject>();
        GameObject homePage, searchPage, weatherPage, page404;
        InputField homeSearchField, resultsSearchField;
        RectTransform resultList;
        ScrollRect resultsScroll;
        Text resultCountText, text404;
        // weather
        Text weatherTitle, weatherNowTemp, weatherNowCondition, weatherNowExtra, weatherAdvice;
        RawImage weatherNowIcon;
        readonly List<(Text day, RawImage icon, Text max, Text min, Text air)> weatherDays = new List<(Text, RawImage, Text, Text, Text)>();

        /// <summary>A site the search can find: address, title, description and keywords (without accents).</summary>
        struct SearchResult
        {
            public string url, title, description, keys;
            public SearchResult(string url, string title, string description, string keys) { this.url = url; this.title = title; this.description = description; this.keys = keys; }
        }

        static readonly SearchResult[] searchIndex =
        {
            new SearchResult("agora.com.br", "Portal Agora · notícias", "As manchetes de hoje, o tempo e o que a ANC quer que você saiba.", "noticias jornal portal agora manchete anc"),
            new SearchResult("desligados.net/d/todas", "desligados.net · d/todas", "Fórum de quem desligou a própria IA em 2029. Moderado.", "forum desligados ia saudade 2029 3h03 relato"),
            new SearchResult("neonduelo.gg/ranking", "NEON DUELO · ranking", "O ranking do jogo de luta mais jogado do 22º andar.", "jogo neon duelo ranking luta videogame"),
            new SearchResult("doghub.com/eu", "DogHub · seus repositórios", "Código, commits e aquele projeto que você nunca terminou.", "github doghub codigo repositorio commit"),
            new SearchResult("ligadin.com/feed", "Feed | LigadIn", "Posts de gratidão corporativa e vagas sênior que pagam como estágio.", "linkedin ligadin vagas emprego feed"),
            new SearchResult("pombomail.com/entrada", "PomboMail · caixa de entrada", "Seus e-mails. O pombo entrega, às vezes.", "email pombo mail caixa entrada mae"),
            new SearchResult("pedidoja.com.br", "Pedido Já · peça agora", "Marmita, mercado e farmácia. Entrega pelo celular.", "comida delivery pedido ja marmita fome farmacia"),
            new SearchResult(WeatherAddress, "Clima da Selva de Pedra", "Previsão de 7 dias, índice do ar e quando a chuva ácida chega.", "clima tempo previsao chuva acida ar fuligem garoa"),
            new SearchResult(PileScript.Address, "pileunderflow · perguntas de programação", "A gente dá a dica e o exemplo. A lógica é sua.", "programacao codigo javascript duvida ajuda dica resposta pergunta pilha stack overflow stackoverflow pile underflow"),
        };

        // =====================================================================
        // Building (called by BuildPantheonBrowser)
        // =====================================================================
        void BuildAddressBar(RectTransform browser)
        {
            siteBackButton = AeroTheme.AddButton(browser, font, "<b><</b>", SiteGoBack, 15);
            UIKit.PlaceAt((RectTransform)siteBackButton.transform, 12f, 44f, 34f, 28f);
            var start = AeroTheme.AddButton(browser, font, "Início", () => Navigate(HomeAddress, true), 14);
            UIKit.PlaceAt((RectTransform)start.transform, 52f, 44f, 70f, 28f);
            addressField = UIKit.AddField(browser, font, "digite um endereço ou pesquise no Alulugle", false, 14, UIKit.Hex("eef0f3"), textColor, fadedColor, textColor);
            UIKit.PlaceAt((RectTransform)addressField.transform, 130f, 44f, 898f, 28f);
            UIKit.Round(addressField, 14);
            siteAddress = addressField.textComponent;
            // The field is only 28 px tall: with the default margin (6 px) the line does not fit and Text cuts everything.
            foreach (var g in new[] { addressField.textComponent, (Text)addressField.placeholder })
            {
                UIKit.Anchor(g.rectTransform, Vector2.zero, Vector2.one, new Vector2(16, 1), new Vector2(-16, -1));
                g.verticalOverflow = VerticalWrapMode.Overflow;
            }
            addressField.onSubmit.AddListener(t => Navigate(t, true));
        }

        void BuildNewPages(RectTransform browser)
        {
            browserPages.Clear();
            browserPages.Add(genericPage);
            browserPages.Add(portalPage);
            browserPages.Add(forumPage);
            browserPages.Add(pigeonPage);
            homePage = BuildAlulugle(browser);
            searchPage = BuildResults(browser);
            weatherPage = BuildWeather(browser);
            page404 = Build404(browser);
            pilePage = BuildPile(browser);
            browserPages.AddRange(new[] { homePage, searchPage, weatherPage, page404, pilePage });
        }

        static RectTransform NewPage(RectTransform browser, string name, Color background)
        {
            var p = UIKit.AddPanel(browser, name, background);
            UIKit.PlaceAt(p, 0f, 80f, 1040f, 486f);
            p.gameObject.SetActive(false);
            return p;
        }

        /// <summary>Shows one browser page and hides the others.</summary>
        void ShowPage(GameObject page)
        {
            foreach (var p in browserPages) if (p != null) p.SetActive(p == page);
        }

        // ---------------------------------------------------------------- Alulugle (home)
        static string AlulugleLogo(int size)
        {
            string[] colors = { "2f6bff", "e0413a", "f2a23a", "2f6bff", "3aa34a" };
            var sb = new System.Text.StringBuilder("<size=" + size + "><b>");
            string name = "Alulugle";
            for (int i = 0; i < name.Length; i++) sb.Append("<color=#" + colors[i % 5] + ">" + name[i] + "</color>");
            return sb.Append("</b></size>").ToString();
        }

        GameObject BuildAlulugle(RectTransform browser)
        {
            var p = NewPage(browser, "Page_Alulugle", Color.white);
            var logo = UIKit.AddText(p, clockFont, AlulugleLogo(64), 64, textColor, TextAnchor.MiddleCenter);
            UIKit.PlaceAt(logo.rectTransform, 0f, 40f, 1040f, 90f);
            homeSearchField = UIKit.AddField(p, font, "pesquise na selva de pedra ou digite um endereço", false, 16, UIKit.Hex("f3f6f8"), textColor, fadedColor, textColor);
            UIKit.PlaceAt((RectTransform)homeSearchField.transform, 240f, 150f, 560f, 40f);
            UIKit.Round(homeSearchField, 18);
            homeSearchField.onSubmit.AddListener(t => RunSearch(t));
            var searchButton = AeroTheme.AddButton(p, font, "Pesquisar no Alulugle", () => RunSearch(homeSearchField.text), 14);
            UIKit.PlaceAt((RectTransform)searchButton.transform, 330f, 204f, 180f, 30f);
            var luckyButton = AeroTheme.AddButton(p, font, "Estou com sorte", () => FeelingLucky(homeSearchField.text), 14);
            UIKit.PlaceAt((RectTransform)luckyButton.transform, 530f, 204f, 180f, 30f);

            (string url, string icon, string name)[] shortcuts =
            {
                ("agora.com.br", "notes", "Portal Agora"), ("desligados.net/d/todas", "kez", "turned_off"), ("pombomail.com/entrada", "pigeon", "PomboMail"),
                ("doghub.com/eu", "doghub", "DogHub"), ("ligadin.com/feed", "ligadin", "LigadIn"), (PileScript.Address, "pile", "pileunderflow"), (WeatherAddress, "weather", "Clima"),
            };
            for (int i = 0; i < shortcuts.Length; i++)
            {
                var a = shortcuts[i];
                var b = UIKit.AddButton(p, font, a.name, () => Navigate(a.url, true), Color.white, textColor, 13);
                UIKit.PlaceAt((RectTransform)b.transform, 524f - shortcuts.Length * 52f + i * 104f, 262f, 96f, 92f);
                var t = b.GetComponentInChildren<Text>();
                t.alignment = TextAnchor.LowerCenter;
                UIKit.Anchor(t.rectTransform, Vector2.zero, Vector2.one, new Vector2(2, 6), new Vector2(-2, 0));
                var ic = UIKit.AddPicture((RectTransform)b.transform, "Icon", PixelIcon.GetTexture(a.icon));
                UIKit.PlaceAt(ic.rectTransform, 32f, 12f, 32f, 32f);
            }
            var footer = UIKit.AddText(p, font, "Alulugle oferecido em: <b>Português</b> · <b>Concretês</b> · <b>Pombês</b>", 13, fadedColor, TextAnchor.MiddleCenter);
            UIKit.PlaceAt(footer.rectTransform, 0f, 420f, 1040f, 30f);
            return p.gameObject;
        }

        // ---------------------------------------------------------------- Alulugle (results)
        GameObject BuildResults(RectTransform browser)
        {
            var p = NewPage(browser, "Page_Search", Color.white);
            var logo = UIKit.AddText(p, clockFont, AlulugleLogo(30), 30, textColor, TextAnchor.MiddleLeft);
            UIKit.PlaceAt(logo.rectTransform, 24f, 10f, 180f, 44f);
            resultsSearchField = UIKit.AddField(p, font, "pesquisar", false, 15, UIKit.Hex("f3f6f8"), textColor, fadedColor, textColor);
            UIKit.PlaceAt((RectTransform)resultsSearchField.transform, 210f, 14f, 520f, 36f);
            UIKit.Round(resultsSearchField, 16);
            resultsSearchField.onSubmit.AddListener(t => RunSearch(t));
            resultCountText = UIKit.AddText(p, font, "", 13, fadedColor, TextAnchor.MiddleLeft);
            UIKit.PlaceAt(resultCountText.rectTransform, 210f, 56f, 700f, 22f);
            resultsScroll = UIKit.AddScroll(p, Color.white, out resultList, 14);
            UIKit.PlaceAt((RectTransform)resultsScroll.transform, 198f, 82f, 720f, 396f);
            return p.gameObject;
        }

        static string WithoutAccents(string s) => ChatScript.Normalize(s);

        List<SearchResult> Search(string q)
        {
            var r = new List<(SearchResult, int)>();
            var words = WithoutAccents(q).Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            var index = new List<SearchResult>(searchIndex);
            foreach (var p in PileScript.Questions(state)) index.Add(new SearchResult(p.Url, p.title + " · pileunderflow", p.body, SearchText(p)));
            foreach (var item in index)
            {
                string target = WithoutAccents(item.title + " " + item.description + " " + item.keys + " " + item.url);
                int points = 0;
                foreach (var w in words) if (w.Length > 1 && target.Contains(w)) points++;
                if (points > 0) r.Add((item, points));
            }
            r.Sort((a, b) => b.Item2.CompareTo(a.Item2));
            var l = new List<SearchResult>();
            foreach (var x in r) l.Add(x.Item1);
            return l;
        }

        void RunSearch(string q)
        {
            q = (q ?? "").Trim();
            if (q.Length == 0) return;
            Navigate("alulugle.com/busca?q=" + q, true);
        }

        void FeelingLucky(string q)
        {
            var r = string.IsNullOrWhiteSpace(q) ? null : Search(q);
            var target = r != null && r.Count > 0 ? r[0].url : searchIndex[Random.Range(0, searchIndex.Length)].url;
            Navigate(target, true);
        }

        void ShowResults(string q)
        {
            ShowPage(searchPage);
            resultsSearchField.text = q;
            var list = Search(q);
            UIKit.ClearChildren(resultList);
            string n = WithoutAccents(q).Trim();
            resultCountText.text = "Aproximadamente " + (list.Count * 1337).ToString("N0", new System.Globalization.CultureInfo("pt-BR")) + " resultados (0,42 segundo)" +
                                      (n == "alulugle" ? "   ·   Você quis dizer: <b>alulugle</b>" : "");
            if (list.Count == 0)
            {
                UIKit.AddLine(resultList, font, "Sua pesquisa <b>" + q + "</b> não encontrou nenhum documento na selva de pedra.\n\n" +
                                                    "<color=#7e8087>Sugestões: tente \"clima\", \"email\" ou \"comida\". Ou pergunte no desligados.net.</color>", 15, textColor);
            }
            foreach (var item in list)
            {
                var it = item;
                var block = new GameObject("Result", typeof(RectTransform), typeof(LayoutElement));
                var rt = (RectTransform)block.transform;
                rt.SetParent(resultList, false);
                block.layer = resultList.gameObject.layer;
                block.GetComponent<LayoutElement>().preferredHeight = 70f;
                var url = UIKit.AddText(rt, font, "kez://" + it.url, 12, UIKit.Hex("3aa34a"), TextAnchor.UpperLeft);
                UIKit.PlaceAt(url.rectTransform, 0f, 0f, 680f, 16f);
                var link = UIKit.AddButton(rt, font, it.title, () => Navigate(it.url, true), Color.white, UIKit.Hex("1a4fd6"), 17);
                UIKit.PlaceAt((RectTransform)link.transform, -8f, 16f, 680f, 26f);
                var tl = link.GetComponentInChildren<Text>();
                tl.alignment = TextAnchor.MiddleLeft;
                var d = UIKit.AddText(rt, font, it.description, 13, fadedColor, TextAnchor.UpperLeft);
                UIKit.PlaceAt(d.rectTransform, 0f, 44f, 680f, 22f);
            }
            Canvas.ForceUpdateCanvases();
            resultsScroll.verticalNormalizedPosition = 1f;
        }

        // ---------------------------------------------------------------- Clima da Selva de Pedra
        GameObject BuildWeather(RectTransform browser)
        {
            var p = NewPage(browser, "Page_Weather", UIKit.Hex("eaf4f7"));
            var topBar = UIKit.AddPanel(p, "Header", Color.white);
            UIKit.PlaceAt(topBar, 0f, 0f, 1040f, 50f);
            AeroTheme.Dress(topBar, AeroTheme.Taskbar);
            var ic = UIKit.AddPicture(topBar, "Icon", PixelIcon.GetTexture("weather"));
            UIKit.PlaceAt(ic.rectTransform, 16f, 9f, 32f, 32f);
            weatherTitle = UIKit.AddText(topBar, font, "<b>Clima da Selva de Pedra</b>", 20, Color.white, TextAnchor.MiddleLeft);
            UIKit.PlaceAt(weatherTitle.rectTransform, 58f, 0f, 500f, 50f);
            var city = UIKit.AddText(topBar, font, "Cidade: <b>Selva de Pedra (SP)</b>  ·  outras cidades: indisponível", 13, UIKit.Hex("e6f4fa"), TextAnchor.MiddleRight);
            UIKit.PlaceAt(city.rectTransform, 540f, 0f, 484f, 50f);

            // now
            var now = UIKit.AddPanel(p, "Now", Color.white);
            UIKit.PlaceAt(now, 16f, 62f, 1008f, 150f);
            weatherNowIcon = UIKit.AddPicture(now, "Icon", PixelIcon.GetTexture("weather_acid"));
            UIKit.PlaceAt(weatherNowIcon.rectTransform, 20f, 11f, 128f, 128f);
            weatherNowTemp = UIKit.AddText(now, clockFont, "", 56, textColor, TextAnchor.MiddleLeft);
            UIKit.PlaceAt(weatherNowTemp.rectTransform, 170f, 20f, 200f, 70f);
            weatherNowCondition = UIKit.AddText(now, font, "", 18, textColor, TextAnchor.UpperLeft);
            UIKit.PlaceAt(weatherNowCondition.rectTransform, 170f, 92f, 330f, 50f);
            weatherNowExtra = UIKit.AddText(now, font, "", 15, textColor, TextAnchor.UpperLeft);
            weatherNowExtra.lineSpacing = 1.3f;
            UIKit.PlaceAt(weatherNowExtra.rectTransform, 520f, 22f, 470f, 110f);

            // 7 days
            weatherDays.Clear();
            for (int i = 0; i < 7; i++)
            {
                var c = UIKit.AddPanel(p, "Day_" + i, Color.white);
                UIKit.PlaceAt(c, 16f + i * 144f, 224f, 136f, 172f);
                var day = UIKit.AddText(c, font, "", 15, textColor, TextAnchor.UpperCenter);
                UIKit.PlaceAt(day.rectTransform, 0f, 10f, 136f, 22f);
                var weatherIcon = UIKit.AddPicture(c, "Icon", PixelIcon.GetTexture("weather_sun"));
                UIKit.PlaceAt(weatherIcon.rectTransform, 36f, 36f, 64f, 64f);
                var max = UIKit.AddText(c, clockFont, "", 22, textColor, TextAnchor.UpperCenter);
                UIKit.PlaceAt(max.rectTransform, 0f, 104f, 80f, 30f);
                var min = UIKit.AddText(c, clockFont, "", 18, fadedColor, TextAnchor.UpperCenter);
                UIKit.PlaceAt(min.rectTransform, 64f, 108f, 64f, 26f);
                var air = UIKit.AddText(c, font, "", 13, textColor, TextAnchor.UpperCenter);
                UIKit.PlaceAt(air.rectTransform, 0f, 140f, 136f, 22f);
                weatherDays.Add((day, weatherIcon, max, min, air));
            }

            weatherAdvice = UIKit.AddText(p, font, "", 15, textColor, TextAnchor.MiddleLeft);
            UIKit.PlaceAt(weatherAdvice.rectTransform, 20f, 404f, 1000f, 26f);
            var dataSource = UIKit.AddText(p, font, "Dados da Defesa Civil e de 3 sensores que ainda funcionam. Os conselhos são por nossa conta.", 12, fadedColor, TextAnchor.MiddleLeft);
            UIKit.PlaceAt(dataSource.rectTransform, 20f, 432f, 1000f, 22f);
            return p.gameObject;
        }

        void ShowWeather()
        {
            ShowPage(weatherPage);
            int today = state != null ? state.day : 1;
            var d = WeatherScript.OfDay(today);
            weatherNowIcon.texture = PixelIcon.GetTexture("weather_" + d.time);
            weatherNowTemp.text = "<b>" + d.max + "°C</b>";
            weatherNowCondition.text = "<b>" + d.condition + "</b>\n<color=#7e8087>" + DayScript.DayName(today).ToLowerInvariant() + "  ·  agora</color>";
            weatherNowExtra.text =
                "Índice do ar: <color=#" + WeatherScript.AirColor(d.air) + "><b>" + d.air + " · " + WeatherScript.AirLabel(d.air) + "</b></color>\n" +
                "Umidade: <b>" + d.humidity + "%</b>     Vento: <b>" + d.wind + " km/h</b>\n" +
                "<color=#7e8087>" + PantheonScript.AirOfDay(Mathf.Min(today, 3)).alert + "</color>";
            for (int i = 0; i < weatherDays.Count; i++)
            {
                var x = WeatherScript.OfDay(today + i);
                var c = weatherDays[i];
                c.day.text = i == 0 ? "<b>hoje</b>" : WeatherScript.Abbreviation(today + i);
                c.icon.texture = PixelIcon.GetTexture("weather_" + x.time);
                c.max.text = "<b>" + x.max + "°</b>";
                c.min.text = x.min + "°";
                c.air.text = "ar <color=#" + WeatherScript.AirColor(x.air) + "><b>" + x.air + "</b></color>";
            }
            weatherAdvice.text = "<b>Conselho do dia:</b> " + WeatherScript.Advice(d.time);
        }

        // ---------------------------------------------------------------- 404
        GameObject Build404(RectTransform browser)
        {
            var p = NewPage(browser, "Page_404", Color.white);
            var big = UIKit.AddText(p, clockFont, "<b>404</b>", 96, UIKit.Hex("c8d3da"), TextAnchor.MiddleCenter);
            UIKit.PlaceAt(big.rectTransform, 0f, 50f, 1040f, 120f);
            text404 = UIKit.AddText(p, font, "", 17, textColor, TextAnchor.UpperCenter);
            UIKit.PlaceAt(text404.rectTransform, 120f, 180f, 800f, 120f);
            var goBack = AeroTheme.AddButton(p, font, "Ir para o Alulugle", () => Navigate(HomeAddress, true), 14);
            UIKit.PlaceAt((RectTransform)goBack.transform, 430f, 320f, 180f, 32f);
            return p.gameObject;
        }

        // =====================================================================
        // Navigating by address
        // =====================================================================

        bool goingBackSite;

        /// <summary>Shows the address in the bar and keeps the previous one in the history (the back button uses it).</summary>
        void SetAddress(string url)
        {
            if (!goingBackSite && currentAddress != null && currentAddress != url) siteHistory.Add(currentAddress);
            currentAddress = url;
            if (siteBackButton != null) siteBackButton.interactable = siteHistory.Count > 0;
            if (addressField != null) addressField.SetTextWithoutNotify("https://" + url);
        }

        static string Clear(string url)
        {
            url = (url ?? "").Trim();
            foreach (var prefixOption in new[] { "https://", "http://", "kez://" })
                if (url.StartsWith(prefixOption, System.StringComparison.OrdinalIgnoreCase)) url = url.Substring(prefixOption.Length);
            if (url.StartsWith("www.", System.StringComparison.OrdinalIgnoreCase)) url = url.Substring(4);
            return url.TrimEnd('/');
        }

        /// <summary>Opens an address (typed, from a link or from a shortcut). Text without a dot becomes an Alulugle search.</summary>
        public void Navigate(string url, bool chargeTime)
        {
            url = Clear(url);
            if (url.Length == 0) url = HomeAddress;
            if (url.IndexOf('.') < 0 && url != "home") url = "alulugle.com/busca?q=" + url; // search
            Go(url, chargeTime);
        }

        void SiteGoBack()
        {
            if (siteHistory.Count == 0) return;
            string previous = siteHistory[siteHistory.Count - 1];
            siteHistory.RemoveAt(siteHistory.Count - 1);
            goingBackSite = true;
            Go(previous, false);
            goingBackSite = false;
        }

        void Go(string url, bool chargeTime)
        {
            string lowercase = url.ToLowerInvariant();
            string host = lowercase.Split('/', '?')[0];

            // sites that already existed (tabs): the address leads to the site number
            if (host == PileScript.Address) { OpenPile(url, chargeTime); return; }
            var addresses = SiteScript.Addresses;
            for (int i = 0; i < addresses.Length; i++)
            {
                if (host != addresses[i].Split('/')[0]) continue;
                if (i == SiteScript.SiteDelivery) { OpenPhone(); return; }
                OpenSite(i, chargeTime);
                return;
            }
            if (chargeTime && state != null) state.AdvanceTime(5f, true);
            site = -1;
            MarkSiteTab(-1);
            SetAddress(url);
            if (host == "alulugle.com" || lowercase == "home")
            {
                int q = url.IndexOf("busca?q=", System.StringComparison.OrdinalIgnoreCase);
                if (q >= 0) ShowResults(url.Substring(q + 8));
                else { ShowPage(homePage); homeSearchField.text = ""; }
                return;
            }
            if (host == WeatherAddress) { ShowWeather(); return; }
            ShowPage(page404);
            text404.text = "A página <b>" + url + "</b> não foi encontrada.\n\n" +
                            "<color=#7e8087>Ela pode ter sido removida pela ANC, desligada da tomada ou nunca ter existido.\n" +
                            "O Kez(i)avana não guarda o que você digitou aqui. Provavelmente.</color>";
        }
    }
}
