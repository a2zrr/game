using UniScape;

string ns = Fichiers.NS;

// valide un fichier XML contre son schema
async Task Valider(string xsd, string xml, string espaceDeNoms = null) {
    await XMLUtils.ValidateXmlFile(espaceDeNoms ?? ns, xsd, xml);
    Console.WriteLine("  fin de la validation de " + Path.GetFileName(xml));
}

// validation de tous les fichiers XML contre leur XSD
Console.WriteLine("1. Validation des XML");
await Valider(Fichiers.Xsd("game.xsd"), Fichiers.Xml("game.xml"));
await Valider(Fichiers.Xsd("assets.xsd"), Fichiers.Xml("assets.xml"));
await Valider(Fichiers.Xsd("floor.xsd"), Fichiers.Xml("floor_0.xml"));
await Valider(Fichiers.Xsd("floor.xsd"), Fichiers.Xml("floor_1.xml"));
await Valider(Fichiers.Xsd("save.xsd"), Fichiers.Xml("save.xml"));
foreach (string fichierProfil in Directory.GetFiles(Fichiers.DossierProfils(), "*.xml"))
    await Valider(Fichiers.Xsd("profile.xsd"), fichierProfil);


// XSLT
Console.WriteLine("2. Transformations XSLT");
foreach (string fichierProfil in Directory.GetFiles(Fichiers.DossierProfils(), "*.xml")) {
    string nom = Path.GetFileNameWithoutExtension(fichierProfil);
    XMLUtils.XslTransform(fichierProfil, Fichiers.Xslt("profile-html.xsl"), Fichiers.Html(nom + ".html"), "playerName", nom);
    Console.WriteLine("  page du joueur : html/" + nom + ".html");
}
XMLUtils.XslTransform(Fichiers.Xml("save.xml"), Fichiers.Xslt("games-list.xsl"), Fichiers.Xml("games.xml"));
Console.WriteLine("  liste des parties : xml/games.xml");
XMLUtils.XslTransform(Fichiers.Xml("save.xml"), Fichiers.Xslt("highscores-html.xsl"), Fichiers.Html("highscores.html"));
Console.WriteLine("  meilleurs scores : html/highscores.html");
// le fichier genere doit aussi etre valide
await Valider(Fichiers.Xsd("games.xsd"), Fichiers.Xml("games.xml"), "");


// XmlReader
Console.WriteLine("3. XmlReader sur assets.xml");
Dictionary<string, InfoAsset> assets = LecteurAssets.Lire(Fichiers.Xml("assets.xml"));
Console.WriteLine("  nombre d'assets : " + assets.Count);
foreach (var asset in assets) {
    InfoAsset info = asset.Value;
    Console.WriteLine("  " + asset.Key + " -> " + info._Fichier + " " + info._Largeur + "x" + info._Hauteur
                      + (info._Solide ? " solide, collision " + info._Empreinte : ""));
}


// DOM + XPath sur save.xml
Console.WriteLine("4. DOM + XPath sur save.xml");
SauvegardeDOM sauvegarde = new SauvegardeDOM(Fichiers.Xml("save.xml"));
Console.WriteLine("  nombre de parties : " + sauvegarde.getXPath("//g:partie").Count);
Console.WriteLine("  profil Alex existe (XPath) : " + SauvegardeDOM.ProfilExiste("Alex"));
Console.WriteLine("  profil Inconnu existe (XPath) : " + SauvegardeDOM.ProfilExiste("Inconnu"));

// modification avec DOM
File.Copy(Fichiers.Xml("save.xml"), Fichiers.Xml("save_dom.xml"), true);
SauvegardeDOM copie = new SauvegardeDOM(Fichiers.Xml("save_dom.xml"));
string id = copie.ProchainId();
copie.AjouterPartie(id, "Alex", DateTime.Today.ToString("yyyy-MM-dd"), "01:20:000", "won");
Console.WriteLine("  partie " + id + " ajoutee dans xml/save_dom.xml");
await Valider(Fichiers.Xsd("save.xsd"), Fichiers.Xml("save_dom.xml"));


// serialisation
Console.WriteLine("5. Serialisation");
GameSettings reglages = new XMLManager<GameSettings>().Load(Fichiers.Xml("game.xml"));
Console.WriteLine("  etages : " + string.Join(", ", reglages._Etages.Select(f => f._Fichier)));
Console.WriteLine("  joueur : vitesse " + reglages._Joueur._Vitesse + ", cafe x" + reglages._Joueur._BoostCafe + "% pendant " + reglages._Joueur._DureeCafe + " s");

Floor etage = new XMLManager<Floor>().Load(Fichiers.Xml("floor_1.xml"));
Console.WriteLine("  " + etage._Nom + " : " + etage._Sol.Count + " zones de sol, " + etage._Murs.Count
                  + " murs, " + etage._Salles.Count + " salles, " + etage._Personnages._Gardes.Count + " gardes");

Profile profil = new Profile(new Joueur("Demo", DateTime.Today.ToString("yyyy-MM-dd")));
profil.AjouterPartie(new Partie("game-901", DateTime.Today.ToString("yyyy-MM-dd"), "00:45:120", Resultat.Gagnee));
profil.AjouterPartie(new Partie("game-902", DateTime.Today.ToString("yyyy-MM-dd"), "01:02:500", Resultat.Perdue));
XMLManager<Profile> manager = new XMLManager<Profile>();
manager.Save(Fichiers.Xml("profile_demo.xml"), profil, Fichiers.Espaces());
Profile charge = manager.Load(Fichiers.Xml("profile_demo.xml"));
Console.WriteLine("  profil charge : " + charge._Joueur._Name + " (" + charge._Joueur._Id + "), cree le " + charge._Joueur._Created);
foreach (Partie partie in charge._Parties)
    Console.WriteLine("    " + partie);
await Valider(Fichiers.Xsd("profile.xsd"), Fichiers.Xml("profile_demo.xml"));

// la regle du nom
try {
    new Joueur("nom avec espace", "2026-12-12");
}
catch (Exception e) {
    Console.WriteLine("  nom refuse : " + e.Message);
}

Console.WriteLine("Fin des tests.");