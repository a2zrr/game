<?xml version="1.0" encoding="UTF-8"?>

<xsl:stylesheet version="1.0"
    xmlns:xsl="http://www.w3.org/1999/XSL/Transform"
    xmlns:g="http://www.univ-grenoble-alpes.fr/l3miage/game"
    >

    <xsl:output method="html" encoding="UTF-8"/>

    <!-- nom du joueur, donne par le programme C#-->
    <xsl:param name="playerName"/>

    <xsl:template match="/">
        <html>
            <head>
                <title>Profil de <xsl:value-of select="$playerName"/></title>
                <link rel="stylesheet" href="../css/profile.css"/>
            </head>
            <body>
                <xsl:apply-templates select="g:profile"/>
            </body>
        </html>
    </xsl:template>

    <xsl:template match="g:profile">
        <header>
            <p class="eyebrow">UNISCAPE</p>
            <h1>Profil du joueur</h1>
            <p>Votre parcours dans la nuit du campus.</p>
        </header>
        <main>
            <section class="player">
                <img src="../UniScape/Content/png/player.png"/>
                <div>
                    <p class="eyebrow">JOUEUR</p>
                    <h2><xsl:value-of select="g:player/g:name"/></h2>
                    <p>Identifiant : <xsl:value-of select="g:player/@id"/></p>
                    <p>Profil créé le <xsl:value-of select="g:player/g:created"/></p>
                </div>
            </section>
            <section class="games">
                <h2>Vos parties</h2>
                <ul><xsl:apply-templates select="g:parties/g:partie"/></ul>
            </section>
        </main>
    </xsl:template>

    <xsl:template match="g:partie">
        <li class="game">
            <div>
                <p class="eyebrow">PARTIE <xsl:value-of select="@id"/></p>
                <h3><xsl:value-of select="@date"/></h3>
            </div>
            <p class="score"><xsl:value-of select="@score"/><span> temps</span></p>
            <p class="result {@result}"><xsl:value-of select="@result"/></p>
        </li>
    </xsl:template>

</xsl:stylesheet>