const fieldIds = [
    "nameInput",
    "pfInput",
    "fullAddressICOInput",
    "cityInput",
    "zipInput"
];

const lockFields = () => {
    fieldIds.forEach(id => {
        const el = document.getElementById(id);
        if (el) el.disabled = true;
    });
};

const pravniFormaMap = {
    "100": "Podnikající fyzická osoba tuzemská",
    "111": "Veřejná obchodní společnost",
    "112": "Společnost s ručením omezeným",
    "113": "Společnost komanditní",
    "115": "Společný podnik",
    "116": "Zájmové sdružení",
    "117": "Nadace",
    "118": "Nadační fond",
    "121": "Akciová společnost",
    "141": "Obecně prospěšná společnost",
    "151": "Komoditní burza",
    "152": "Garanční fond obchodníků s cennými papíry",
    "161": "Ústav",
    "205": "Družstvo",
    "301": "Státní podnik",
    "302": "Národní podnik",
    "313": "Česká národní banka",
    "325": "Organizační složka státu",
    "326": "Stálý rozhodčí soud",
    "331": "Příspěvková organizace zřízená územním samosprávným celkem",
    "332": "Státní příspěvková organizace",
    "352": "Správa železniční dopravní cesty, státní organizace",
    "353": "Rada pro veřejný dohled nad auditem",
    "361": "Veřejnoprávní instituce",
    "362": "Česká tisková kancelář",
    "381": "Státní fond ze zákona",
    "382": "Státní fond ze zákona nezapisující se do obchodního rejstříku",
    "391": "Zdravotní pojišťovna (mimo VZP)",
    "392": "Všeobecná zdravotní pojišťovna",
    "421": "Odštěpný závod zahraniční právnické osoby",
    "422": "Organizační složka zahraničního nadačního fondu",
    "423": "Organizační složka zahraniční nadace",
    "424": "Zahraniční fyzická osoba",
    "425": "Odštěpný závod zahraniční fyzické osoby",
    "426": "Zastoupení zahraniční banky",
    "501": "Odštěpný závod",
    "521": "Samostatná drobná provozovna (obecního úřadu)",
    "525": "Vnitřní organizační jednotka organizační složky státu",
    "601": "Vysoká škola (veřejná, státní)",
    "641": "Školská právnická osoba",
    "701": "Státní podnik",
    "704": "Zvláštní organizace pro zastoupení českých zájmů v mezinárodních nevládních organizacích",
    "706": "Spolek",
    "707": "Odborová organizace",
    "708": "Organizace zaměstnavatelů",
    "711": "Politická strana, politické hnutí",
    "721": "Církve a náboženské společnosti",
    "722": "Evidované církevní právnické osoby",
    "723": "Svazy církví a náboženských společností",
    "734": "Organizační jednotka zvláštní organizace pro zastoupení českých zájmů v mezinárodních nevládních organizacích",
    "736": "Pobočný spolek",
    "745": "Komora (hospodářská, agrární)",
    "751": "Zájmové sdružení právnických osob",
    "761": "Honební společenstvo",
    "771": "Dobrovolný svazek obcí",
    "801": "Obec",
    "804": "Kraj",
    "805": "Regionální rada regionu soudržnosti",
    "811": "Městská část, městský obvod",
    "901": "Zahraniční osoba",
    "906": "Zahraniční spolek",
    "907": "Mezinárodní odborová organizace",
    "908": "Mezinárodní organizace zaměstnavatelů",
    "911": "Zahraniční právnická osoba",
    "921": "Mezinárodní nevládní organizace",
    "922": "Organizační jednotka mezinárodní nevládní organizace",
    "931": "Evropské hospodářské zájmové sdružení",
    "932": "Evropská společnost",
    "933": "Evropská družstevní společnost",
    "936": "Zahraniční pobočný spolek",
    "941": "Evropské seskupení pro územní spolupráci",
    "951": "Mezinárodní vojenská organizace vzniklá na základě mezinárodní smlouvy",
    "960": "Právnická osoba zřízená zvláštním zákonem zapisovaná do veřejného rejstříku",
    "961": "Svěřenský fond",
    "962": "Zahraniční svěřenský fond"
};

async function checkIco() {
    const icoInput = document.getElementById("icoInput");
    const errorEl = document.getElementById("icoError");
    const ico = icoInput.value.trim();

    if (ico.length !== 8 || isNaN(ico)) {
        errorEl.textContent = "Zadejte platné 8místné IČO";
        errorEl.style.display = "block";
        lockFields();
        return;
    }

    try {
        const resp = await fetch(`/api/ares/${ico}`);
        if (!resp.ok) throw new Error("ARES API vrátilo chybu.");
        const data = await resp.json();
        const subjekt = data.zaznamy?.[0];

        if (!subjekt) {
            errorEl.textContent = "Subjekt nebyl nalezen.";
            errorEl.style.display = "block";
            lockFields();
            return;
        }

        errorEl.style.display = "none";

        document.getElementById("nameInput").value = subjekt.obchodniJmeno ?? "";

        const pfKod = subjekt.pravniFormaRos;
        const pfNazev = pravniFormaMap[pfKod] ?? "Neznámá forma";
        document.getElementById("pfInput").value = `${pfKod} : ${pfNazev}`;

        const adresa = subjekt.sidlo;
        if (adresa) {
            const ulice = adresa.nazevUlice ?? "";
            const cp = adresa.cisloDomovni ?? "";
            const co = adresa.cisloOrientacni ?? "";
            const cop = adresa.cisloOrientacniPismeno ?? "";
            const castObce = adresa.nazevCastiObce ?? "";
            const psc = adresa.psc ?? "";
            const mestskyObvod = adresa.nazevMestskehoObvodu ?? "";

            const adresaText = `${ulice} ${cp}/${co}${cop}, ${castObce}, ${psc} ${mestskyObvod}`;

            document.getElementById("fullAddressICOInput").value = adresaText;
            document.getElementById("addressInput").value = `${ulice} ${cp}/${co}${cop}`;
            document.getElementById("cityInput").value = mestskyObvod;
            document.getElementById("zipInput").value = psc.toString();
        }
    } catch (err) {
        console.error("Chyba při volání backend proxy na ARES:", err);
        errorEl.textContent = "Nepodařilo se načíst data z ARES.";
        errorEl.style.display = "block";
        lockFields();
    }
}


window.addEventListener("DOMContentLoaded", () => {
    lockFields();

    document.getElementById("icoInput").addEventListener("keyup", e => {
        if (e.key === "Enter") checkIco();
    });

    document.getElementById("icoLookupBtn").addEventListener("click", checkIco);
});
