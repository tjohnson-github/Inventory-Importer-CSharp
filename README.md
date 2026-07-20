To use this application, you'll need to set your Google application default credentials. You'll also need an App.config with the following information:

```
<?xml version="1.0" encoding="utf-8" ?>
<configuration>
	<appSettings>
		<add key="standardMappingsSpreadsheetId" value="{your spreadsheet id}" />
		<add key="advancedMappingsSpreadsheetId" value="{your spreadsheet id}" />
		<add key="prePricedItemsSpreadsheetId" value="{your spreadsheet id}" />
		<add key="sqlConnectionString" value="{your SQL connection string}" />
	</appSettings>
</configuration>
```