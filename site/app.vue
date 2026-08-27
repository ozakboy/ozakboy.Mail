<script setup lang="ts">
// JSON-LD 結構化資料 — 讓 Google 認得這是 SoftwareApplication
// 出現在 rich result / knowledge graph 機率提升
const jsonLd = {
  '@context': 'https://schema.org',
  '@type': 'SoftwareApplication',
  name: 'Ozakboy.Mail',
  alternateName: ['Ozakboy.Mail .NET SMTP Library'],
  applicationCategory: 'DeveloperApplication',
  applicationSubCategory: 'Email Library',
  operatingSystem: 'Cross-platform (.NET Standard 2.0+, .NET 8/9/10)',
  description:
    'Send system email from .NET with one configuration section and one call. Synchronous SendMail and asynchronous SendMailAsync, multiple recipients, CC, attachments, HTML bodies, and STARTTLS / implicit SSL handled for you. Built on MailKit, so port 465 (implicit SSL) and port 587 (STARTTLS) both work out of the box.',
  url: 'https://ozakboy.github.io/ozakboy.Mail/',
  downloadUrl: 'https://www.nuget.org/packages/Ozakboy.Mail/',
  image: 'https://ozakboy.github.io/ozakboy.Mail/logo.png',
  author: {
    '@type': 'Person',
    name: 'ozakboy',
    url: 'https://github.com/ozakboy',
  },
  license: 'https://opensource.org/licenses/MIT',
  programmingLanguage: 'C#',
  offers: {
    '@type': 'Offer',
    price: '0',
    priceCurrency: 'USD',
  },
  softwareVersion: '1.1.0',
}

useHead({
  script: [
    {
      type: 'application/ld+json',
      innerHTML: JSON.stringify(jsonLd),
    },
  ],
})
</script>

<template>
  <NuxtLayout>
    <NuxtPage />
  </NuxtLayout>
</template>
