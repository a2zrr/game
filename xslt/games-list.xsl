<?xml version="1.0" encoding="UTF-8"?>

<xsl:stylesheet version="1.0"
    xmlns:xsl="http://www.w3.org/1999/XSL/Transform"
    xmlns:g="http://www.univ-grenoble-alpes.fr/l3miage/game"
    >

    <xsl:output method="xml" encoding="UTF-8" indent="yes"/>

    <xsl:template match="/">
        <games>
            <xsl:apply-templates select="g:saves/g:partie"/>
        </games>
    </xsl:template>

    <xsl:template match="g:partie">
        <game id="{@id}">
            <player file="{concat('profiles/', @playerName, '.xml')}"><xsl:value-of select="@playerName"/></player>
            <date><xsl:value-of select="@date"/></date>
            <score><xsl:value-of select="@score"/></score>
        </game>
    </xsl:template>

</xsl:stylesheet>