$ErrorActionPreference = 'Stop'

$packageName='ncrunch-vs2026'
$url32='https://s3.amazonaws.com/downloads.ncrunch.net/NCrunch_VS2026_5.22.0.5.msi'
$checksum32='7B77766FD30FAB3DF127070C6100B06381308930556C93E23ED9E0B0C4536946'
 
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
