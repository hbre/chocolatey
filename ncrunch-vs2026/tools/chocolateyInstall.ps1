$ErrorActionPreference = 'Stop'

$packageName='ncrunch-vs2026'
$url32='https://s3.amazonaws.com/downloads.ncrunch.net/NCrunch_VS2026_5.23.0.1.msi'
$checksum32='54EEDFDDCA174915CD2665585D40F56682AA832FC0782701D4E051F8D3AD20FB'
 
$ErrorActionPreference = 'Stop'
 
$packageArgs = @{
  packageName            = $packageName
  fileType               = 'MSI'
  url                    = $url32
  checksum               = $checksum32
  checksumType           = 'sha256'
  validExitCodes         = @(0)  
  silentArgs             = '/quiet'
}

Install-ChocolateyPackage @packageArgs
