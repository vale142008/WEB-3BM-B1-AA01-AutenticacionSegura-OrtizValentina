-- Script inicial para crear la base de datos en SQL Server (SSMS / sqlcmd)
-- Ejecutar antes de 01_SchemaIdentity.sql si no se usa "dotnet ef database update"

IF DB_ID(N'TallerAutomotrizAuthDb') IS NULL
BEGIN
    CREATE DATABASE [TallerAutomotrizAuthDb];
END
GO

USE [TallerAutomotrizAuthDb];
GO
