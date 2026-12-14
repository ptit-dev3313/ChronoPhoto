# ChronoPhoto

Application Windows en français pour renommer des photos selon la **date de prise de vue** affichée dans l’Explorateur Windows.

[Installer ChronoPhoto](https://github.com/ptit-dev3313/ChronoPhoto/releases/latest/download/ChronoPhoto-Setup.msi) · [Version portable](https://github.com/ptit-dev3313/ChronoPhoto/releases/latest/download/ChronoPhoto.exe)

Windows 10 ou 11 avec .NET Framework 4.8. Les fichiers ne portent pas de signature Authenticode.

## Utilisation

1. Sélectionne des photos, ouvre un dossier ou dépose les fichiers dans la fenêtre. Les sous-dossiers sont ignorés.
2. Vérifie l’aperçu. Une prise de vue du 11 février 2026 à 20 h 44 min 43 s donne IMG_20260211_204443.jpg.
3. Clique sur **Renommer** et confirme. Tu peux annuler le dernier lot avant de fermer la fenêtre.

Les extensions sont conservées. En cas de conflit, ChronoPhoto ajoute _01, _02, etc. Les fichiers sans date de prise de vue lisible restent intacts. La prise en charge des formats dépend des codecs et gestionnaires de métadonnées Windows.

## Confidentialité et mises à jour

Les photos et leurs métadonnées restent sur le PC. Au lancement, ChronoPhoto contacte GitHub Releases pour vérifier la dernière version stable. GitHub reçoit les informations normales d’une requête réseau, dont l’adresse IP. Le renommage fonctionne aussi hors connexion.

Depuis la version 1.3, une fenêtre propose **Mettre à jour maintenant** ou **Plus tard**. Le premier choix télécharge la mise à jour, puis ferme l’application pour lancer son installation. Rouvre ensuite ChronoPhoto. Le second reporte la proposition au prochain démarrage. Le bouton **Vérifier les mises à jour** permet de relancer la recherche à tout moment. La version 1.2 applique encore cette première mise à niveau à la fermeture. Le manifeste est vérifié par signature RSA-SHA256 avec la clé publique intégrée. Le téléchargement doit correspondre à l’empreinte SHA-256 signée. La version portable nécessite un dossier accessible en écriture. En cas de problème, utilise les liens ci-dessus.

## Compilation et tests

Sous Windows avec le SDK .NET 10 et Windows PowerShell 5.1, lance les commandes suivantes depuis la racine du dépôt.

    ./build.ps1
    powershell.exe -NoProfile -File check.ps1

Le script installe WiX 4.0.6 localement et produit le MSI et l’EXE dans dist. Les tests génèrent des JPEG temporaires.

## Publication par le mainteneur

Incrémente la version dans le projet et dans Setup.wxs, puis compile. Depuis le profil Windows qui détient la clé de publication, lance les commandes suivantes.

    powershell.exe -NoProfile -File sign.ps1
    powershell.exe -NoProfile -File check.ps1

Publie ensemble ChronoPhoto.exe, ChronoPhoto-Setup.msi, update.txt et update.sig dans une release stable. Seule la clé publique est incluse dans ce dépôt. Une nouvelle clé ne sera pas reconnue par les versions déjà distribuées.
