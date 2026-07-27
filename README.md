To use the inventory importer desktop application, you'll need to set your Google application default credentials. You'll also need an App.config with the following information:

```
<?xml version="1.0" encoding="utf-8" ?>
<configuration>
	<appSettings>
		<add key="standardMappingsSpreadsheetId" value="<your spreadsheet id>" />
		<add key="advancedMappingsSpreadsheetId" value="<your spreadsheet id>" />
		<add key="prePricedItemsSpreadsheetId" value="<your spreadsheet id>" />
		<add key="sqlConnectionString" value="<your SQL connection string>" />
	</appSettings>
</configuration>
```

To use the automtic email importer service, you'll need to set your Google application default credentials. You'll also need to add this information to the appsettings.json:

```
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.Hosting.Lifetime": "Information"
    }
  },
  "AppSettings": {
    "GmailUsername": "<your username>",
    "GmailPassword": "<your password>",
    "StandardMappingsSpreadsheetId": "<your spreadsheet id>",
    "AdvancedMappingsSpreadsheetId": "<your spreadsheet id>",
    "PrePricedItemsSpreadsheetId": "<your spreadsheet id>",
    "SqlConnectionString": "<your SQL connection string>",
    "SubscriberEmail": "<the email that the staged files will be sent to>",
    "Alias": "<the email that the vendor files are sent to>",
    "VendorSettings": {
      "<a vendor's email address>": {
        "VendorNumber": "<the vendor number>",
        "Department": <the department number>,
		"TaxCode": "<a tax code>"
      }
    }
  }
}
```