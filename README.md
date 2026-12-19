# FFMpegDownloader

FFMpegDownloader est une application Windows permettant de télécharger des médias à partir d'une URL grâce à [FFMpeg](https://ffmpeg.org/).

L'application propose une interface graphique simple permettant de configurer les téléchargements et de suivre leur progression.

## Fonctionnalités

- Téléchargement de médias à partir d'URLs.
- Personnalisation des requêtes HTTP.
- Configuration des métadonnées des médias.
- Gestion d'une file d'attente de téléchargements.
- Suivi de la progression et de l'état des téléchargements.
- Consultation des logs FFmpeg.

## Technologies

- C#
- .NET
- WPF
- [WPF UI](https://github.com/lepoco/wpfui)
- [FFmpeg](https://ffmpeg.org/)
- [Inno Setup](https://jrsoftware.org/isinfo.php)

## Installation

Pour générer et installer l'application depuis les sources :

1. Cloner le dépôt GitHub.
2. Ouvrir la solution dans Visual Studio.
3. Publier le projet depuis Visual Studio.
4. Générer l'installateur à l'aide d'Inno Setup.
5. Exécuter le fichier d'installation généré.
