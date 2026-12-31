# Security

The distributed `release/WolfOSP-SpawnTimer.exe` is built from the public
`source/` tree. You can reproduce it and compare hashes with
`release/SHA256SUMS.txt`.

- The tool reads local WolfOSP demo/log files and captures the game window to
  read reinforcement digits. It does not modify game files or game memory, and
  it does not transmit data over the network.
- The launcher enables local demo recording and logging (`+set cl_autoRecordDemo 1`
  and `+set logfile 2`), which writes files to your WolfOSP profile and uses disk
  space.
- Report suspected vulnerabilities privately via GitHub Security Advisories for
  this repository rather than posting an exploit publicly.

Never share your GitHub password in issues or pull requests; use a Personal
Access Token for API and Git authentication.
