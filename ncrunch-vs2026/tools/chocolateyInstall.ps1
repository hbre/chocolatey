$ErrorActionPreference = 'Stop'

$packageName='ncrunch-vs2026'
$url32='https://s3.amazonaws.com/downloads.ncrunch.net/NCrunch_VS2026_5.21.0.10.msi'
$checksum32='466E913D0602D84389EE5E100EA6C1488DBB2584A728AB0D83D93EC33DD8A161'
 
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
