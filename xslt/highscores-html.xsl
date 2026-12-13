<?xml version="1.0" encoding="UTF-8"?>
<xsl:stylesheet version="1.0"
    xmlns:xsl="http://www.w3.org/1999/XSL/Transform"
    xmlns:g="http://www.univ-grenoble-alpes.fr/l3miage/game"
    >

    <xsl:output method="html" encoding="UTF-8"/>

    <xsl:template match="/">
        <html>
            <head>
                <title>Meilleurs scores</title>
                <link rel="stylesheet" href="../css/highscores.css"/>
            </head>
            <body>
                <header>
                    <p class="eyebrow">UNISCAPE</p>
                    <h1>Meilleurs scores</h1>
                    <p>Les meilleures parties gagnées sur le campus.</p>
                </header>
                <main>
                    <section class="scores">
                        <h2>Classement</h2>
                        <ol>
                            <!-- on trie les parties gagnees par temps, puis on ne garde que les 10 premieres -->
                            <xsl:for-each select="g:saves/g:partie[@result='won']">
                                <xsl:sort select="@score" data-type="text" order="ascending"/>
                                <xsl:if test="position() &lt;= 10">
                                    <li class="score-card">
                                        <span class="rank"><xsl:value-of select="position()"/></span>
                                        <div class="player">
                                            <h3><xsl:value-of select="@playerName"/></h3>
                                            <p><xsl:value-of select="@date"/></p>
                                        </div>
                                        <p class="points"><xsl:value-of select="@score"/><span> temps</span></p>
                                    </li>
                                </xsl:if>
                            </xsl:for-each>
                        </ol>
                    </section>
                </main>
            </body>
        </html>
    </xsl:template>

</xsl:stylesheet>