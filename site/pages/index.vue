<script setup>
useHead({ title: 'Ozakboy.Mail — One-line SMTP mail for .NET' })
const localePath = useLocalePath()

const features = [
  { key: 'port465', icon: '🔐' },
  { key: 'dualApi', icon: '⚡' },
  { key: 'errors', icon: '🧭' },
  { key: 'targets', icon: '📦' },
  { key: 'narrow', icon: '✉️' },
  { key: 'config', icon: '⚙️' },
]
</script>

<template>
  <div>
    <!-- Hero -->
    <section class="bg-gradient-to-br from-brand-900 via-brand-700 to-brand-500 text-white">
      <div class="max-w-6xl mx-auto px-4 py-20 sm:py-28 text-center">
        <h1 class="text-5xl sm:text-7xl font-extrabold tracking-tight">
          {{ $t('home.hero.title') }}
        </h1>
        <p class="mt-5 text-xl sm:text-2xl font-semibold text-white">
          {{ $t('home.hero.tagline') }}
        </p>
        <p class="mt-5 text-base sm:text-lg text-brand-50 max-w-3xl mx-auto leading-relaxed">
          {{ $t('home.hero.subtitle') }}
        </p>
        <p class="mt-8 text-brand-100 tracking-[0.6em]" aria-hidden="true">✉ · · · ✈</p>
        <div class="mt-8 flex justify-center gap-3 flex-wrap">
          <NuxtLink
            :to="localePath('/docs/getting-started')"
            class="bg-white text-brand-900 px-6 py-3 rounded font-semibold hover:bg-brand-50 transition"
          >
            {{ $t('home.hero.install') }}
          </NuxtLink>
          <a
            href="https://github.com/ozakboy/ozakboy.Mail"
            target="_blank"
            rel="noopener"
            class="bg-brand-900/40 text-white px-6 py-3 rounded font-semibold hover:bg-brand-900/60 border border-white/30 transition"
          >
            {{ $t('home.hero.github') }}
          </a>
        </div>
      </div>
    </section>

    <!-- Features -->
    <section class="max-w-6xl mx-auto px-4 py-16 sm:py-20">
      <h2 class="text-3xl sm:text-4xl font-bold text-center mb-12">
        {{ $t('home.features.title') }}
      </h2>
      <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-6">
        <div
          v-for="f in features"
          :key="f.key"
          class="bg-white border border-slate-200 rounded-lg p-6 hover:shadow-lg hover:border-brand-500 transition"
        >
          <div class="text-3xl mb-3">{{ f.icon }}</div>
          <h3 class="font-bold text-lg mb-2">
            {{ $t(`home.features.items.${f.key}.title`) }}
          </h3>
          <p class="text-slate-600 text-sm leading-relaxed">
            {{ $t(`home.features.items.${f.key}.desc`) }}
          </p>
        </div>
      </div>
    </section>

    <!-- Quick Start -->
    <section class="bg-white py-16 sm:py-20 border-t border-slate-200">
      <div class="max-w-4xl mx-auto px-4">
        <h2 class="text-3xl sm:text-4xl font-bold text-center mb-12">
          {{ $t('home.quickstart.title') }}
        </h2>
        <div class="space-y-8">
          <div>
            <h3 class="font-semibold text-lg mb-3">{{ $t('home.quickstart.step1') }}</h3>
            <pre class="bg-slate-900 text-slate-100 rounded p-4 text-sm overflow-x-auto"><code>dotnet add package Ozakboy.Mail</code></pre>
          </div>
          <div>
            <h3 class="font-semibold text-lg mb-3">{{ $t('home.quickstart.step2') }}</h3>
            <pre class="bg-slate-900 text-slate-100 rounded p-4 text-sm overflow-x-auto"><code>{
  "SmtpMailConfig": {
    "Host": "smtp.gmail.com",
    "Port": 587,
    "UserName": "your-email@gmail.com",
    "Password": "your-app-password",
    "Name": "Sender display name"
  }
}</code></pre>
          </div>
          <div>
            <h3 class="font-semibold text-lg mb-3">{{ $t('home.quickstart.step3') }}</h3>
            <pre class="bg-slate-900 text-slate-100 rounded p-4 text-sm overflow-x-auto"><code>using Ozakboy.Mail;

IMail mail = new Mail(configuration);

var receivers = new List&lt;MailInfo&gt; { new MailInfo("someone@example.com", "Someone") };

mail.SendMail(
    receivers,
    null,                                       // CC
    null,                                       // attachments
    "Your nightly report is ready",
    "&lt;p&gt;The report finished at 03:00.&lt;/p&gt;");

// 非同步版本,支援取消 / async, with cancellation
IMailAsync mailAsync = new Mail(configuration);

await mailAsync.SendMailAsync(
    receivers,
    null,
    null,
    "Your nightly report is ready",
    "&lt;p&gt;The report finished at 03:00.&lt;/p&gt;",
    true,
    cancellationToken);</code></pre>
          </div>
        </div>
      </div>
    </section>
  </div>
</template>
