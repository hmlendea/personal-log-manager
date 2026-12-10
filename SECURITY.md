# Security Policy

This document describes the security policy for Personal Log Manager, including supported versions, vulnerability reporting, scope, and coordinated disclosure expectations.

## 📑 Table of Contents

- [Supported Versions](#supported-versions)
- [Reporting a Vulnerability](#reporting-a-vulnerability)
- [Scope](#scope)
- [Disclosure Policy](#disclosure-policy)
- [Automated Security Scanning](#automated-security-scanning)
- [Safe Harbour](#safe-harbour)
- [Recognition](#recognition)

## 🛡️ Supported Versions

Use this table to indicate which project versions currently receive security maintenance.

| Version | Distribution Channel | Supported |
|---------|--------------------|-----------|
| Latest version | GitHub Releases | ✅ |
| Preceding versions | Any distribution channel | ❌ |

## 🚨 Reporting a Vulnerability

Please do not disclose suspected vulnerabilities publicly before maintainers have had an opportunity to validate and remediate them.

To report a vulnerability:
- [GitHub Security Advisories](https://github.com/hmlendea/personal-log-manager/security/advisories)
- Contact the maintainers directly

## 📌 Scope

The original maintainers are not responsible for changes, modifications, or security issues introduced by downstream forks.

The subsequent report categories are in scope for this repository:
- API authentication and authorisation bypasses
- HMAC verification weaknesses
- Log data injection or tampering
- JSON persistence corruption or unauthorised access
- Request validation failures
- Path traversal in log store configuration

The subsequent categories are out of scope unless explicitly stated to the contrary:
- Security issues in downstream forks or modified distributions
- Operator infrastructure (reverse proxies, TLS termination, host OS, container runtime)
- Third-party integrations configured by operators (object storage, email providers, authentication services)
- Denial of service via resource exhaustion without a specific application flaw
- Issues requiring physical access to the operator's deployment

## 📢 Disclosure Policy

This project follows coordinated disclosure:
1. Vulnerabilities are investigated privately.
2. A remediation plan is prepared and validated.
3. Public disclosure is published after a fix, mitigation, or agreed risk decision is available.
4. Credit is attributed in accordance with reporter preference and project policy.

## 🔍 Automated Security Scanning

This repository runs automated security scans on every push to and pull request against `master`, and weekly on a schedule. The scan includes:
- **CodeQL static analysis** analyses the C# source for security vulnerabilities and code-quality issues.
- **Dependency vulnerability scanning** checks the restored NuGet dependency graph, including transitive packages, for known vulnerable packages.

Results are published to the [Security](https://github.com/hmlendea/personal-log-manager/security) tab and the [Actions](https://github.com/hmlendea/personal-log-manager/actions/workflows/security.yml) workflow page.

## 🧾 Safe Harbour

If your research is conducted in good faith, confined to authorised scope, and disclosed responsibly, the maintainers will not pursue action for policy-compliant activity.

## 🙏 Recognition

We appreciate responsible disclosure. Reporters who desire public attribution may be acknowledged in release notes, advisories, or a dedicated acknowledgements section.